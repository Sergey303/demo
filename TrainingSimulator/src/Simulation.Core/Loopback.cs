using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace Simulation.Core;

public sealed record Request(Command? Command);
public sealed record Reply(bool Accepted, long Ack, string ScenarioHash, int IncidentCount, Snapshot State);

public sealed class Authority : IAsyncDisposable
{
    private readonly World world;
    private readonly string scenarioHash;
    private readonly TcpListener listener;
    private readonly CancellationTokenSource stop = new();
    private readonly Task loop;
    private readonly object gate = new();
    private long ack;

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    public Authority(Scenario scenario, int port)
    {
        scenarioHash = Wire.Hash(scenario);
        world = new(scenario);
        world.StartOrResume();
        listener = new(IPAddress.Loopback, port);
        listener.Start(4);
        loop = Listen();
    }

    private async Task Listen()
    {
        var clients = new List<Task>();
        try
        {
            while (!stop.IsCancellationRequested)
            {
                TcpClient client = await listener.AcceptTcpClientAsync(stop.Token);
                clients.RemoveAll(task => task.IsCompletedSuccessfully);
                if (clients.Count < 4) clients.Add(Serve(client));
                else client.Dispose();
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        finally { await Task.WhenAll(clients); }
    }

    private async Task Serve(TcpClient client)
    {
        using (client)
        {
            try
            {
                client.NoDelay = true;
                using NetworkStream stream = client.GetStream();
                while (!stop.IsCancellationRequested)
                {
                    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                    deadline.CancelAfter(TimeSpan.FromSeconds(30));
                    Request request = await Frames.Read<Request>(stream, 512, deadline.Token);
                    Reply reply;
                    lock (gate)
                    {
                        bool accepted = request.Command is null;
                        if (request.Command is Command command && command.Sequence == ack + 1 && world.Step(command))
                        {
                            ack = command.Sequence;
                            accepted = true;
                        }
                        Snapshot state = world.State;
                        reply = new(accepted, ack, scenarioHash, state.Events.Length,
                            state.Events.Length <= 32 ? state : state with { Events = state.Events[^32..] });
                    }
                    await Frames.Write(stream, reply, Frames.SnapshotLimit, deadline.Token);
                }
            }
            catch (Exception e) when (e is IOException or InvalidDataException or SocketException or OperationCanceledException or JsonException)
            {
                // A disconnected or malformed peer cannot stop the listener.
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        stop.Cancel();
        try { await loop; }
        finally
        {
            listener.Stop();
            stop.Dispose();
        }
    }
}

public sealed class Peer : IDisposable
{
    private readonly TcpClient client = new(AddressFamily.InterNetwork);
    private readonly SemaphoreSlim exchange = new(1);
    private readonly NetworkStream stream;

    public Peer(int port)
    {
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            client.ConnectAsync(IPAddress.Loopback, port, deadline.Token).AsTask().GetAwaiter().GetResult();
            client.NoDelay = true;
            stream = client.GetStream();
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public async Task<Reply> Send(Command? command = null)
    {
        if (!await exchange.WaitAsync(0)) throw new InvalidOperationException("Only one request may be in flight.");
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await Frames.Write(stream, new Request(command), 512, deadline.Token);
            return await Frames.Read<Reply>(stream, Frames.SnapshotLimit, deadline.Token);
        }
        catch
        {
            client.Dispose();
            throw;
        }
        finally { exchange.Release(); }
    }

    public void Dispose()
    {
        client.Dispose();
        exchange.Dispose();
    }
}

internal static class Frames
{
    public const int SnapshotLimit = 64 * 1024;

    public static async Task<T> Read<T>(Stream stream, int limit, CancellationToken token)
    {
        byte[] header = new byte[4];
        await stream.ReadExactlyAsync(header, token);
        int length = BinaryPrimitives.ReadInt32BigEndian(header);
        if (length < 1 || length > limit) throw new InvalidDataException("Invalid frame length.");
        byte[] body = new byte[length];
        await stream.ReadExactlyAsync(body, token);
        return JsonSerializer.Deserialize<T>(body, Wire.Json) ?? throw new JsonException("Null frame.");
    }

    public static async Task Write<T>(Stream stream, T message, int limit, CancellationToken token)
    {
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(message, Wire.Json);
        if (payload.Length > limit) throw new InvalidDataException("Frame too large.");
        byte[] frame = new byte[4 + payload.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame, payload.Length);
        payload.CopyTo(frame, 4);
        await stream.WriteAsync(frame, token);
    }
}
