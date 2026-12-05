using System.Text.Json;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using Simulation.Core;
using Simulation.Scenarios;

namespace Simulation.OpenGL;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            string mode = args.Length == 0 ? "play" : args[0];
            if (mode is not ("play" or "smoke" or "verify" or "server" or "connect") ||
                args.Length > 3 || (mode is "smoke" or "verify" or "server" or "connect" && args.Length != 3))
                throw new ArgumentException("Usage: play [scenario] [replay-output] | smoke basic DIR | verify SCENARIO REPLAY | server SCENARIO PORT | connect SCENARIO PORT");
            string name = args.Length > 1 ? args[1] : "basic";
            string path = Path.HasExtension(name) ? name : Path.Combine(AppContext.BaseDirectory, "scenarios", name + ".json");
            Scenario scenario = RouteFiles.LoadExercise(path);
            if (mode == "verify")
            {
                Snapshot result = Replay.Verify(scenario, Replay.Load(args[2]));
                Console.WriteLine(JsonSerializer.Serialize(ReplayResult.FromSnapshot(result), Wire.Json));
                return 0;
            }
            if (mode == "server")
            {
                using var cancel = new CancellationTokenSource();
                Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };
                await using var server = new Authority(scenario, Port(args[2]));
                Console.WriteLine($"Listening on 127.0.0.1:{server.Port}. Press Ctrl+C to stop.");
                await Task.Delay(Timeout.Infinite, cancel.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                return 0;
            }

            string? smoke = mode == "smoke" ? args[2] : null;
            if (smoke is not null && name != "basic") throw new ArgumentException("Smoke requires the bundled basic exercise.");
            using var peer = mode == "connect" ? new Peer(Port(args[2])) : null;
            var settings = new NativeWindowSettings
            {
                ClientSize = new Vector2i(960, 640),
                Title = "Training Simulator",
                API = ContextAPI.OpenGL,
                APIVersion = new Version(3, 3),
                Profile = ContextProfile.Core,
                Flags = ContextFlags.ForwardCompatible
            };
            using var window = new TrainingWindow(settings, scenario, smoke,
                mode == "play" && args.Length == 3 ? args[2] : null, peer);
            window.Run();
            if (smoke is not null && !window.SmokePassed) throw new InvalidOperationException("Smoke closed before completion.");
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 1;
        }
    }

    private static int Port(string value) => int.TryParse(value, out int port) && port is > 0 and <= 65535
        ? port : throw new ArgumentException("Port must be between 1 and 65535.");
}
