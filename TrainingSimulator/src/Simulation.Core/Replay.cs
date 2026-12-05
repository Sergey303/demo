using System.Text.Json;

namespace Simulation.Core;

public sealed record Checkpoint(int Tick, string Hash);
public sealed record Recording(int EngineVersion, int TickRate, int ScenarioVersion, string ScenarioHash,
    string InitialHash, Command[] Commands, Checkpoint[] Checkpoints, Phase Result, int Score);

public sealed record ReplayResult(int Tick, Phase Phase, int Score, string Hash)
{
    public static ReplayResult FromSnapshot(Snapshot snapshot) =>
        new(snapshot.Tick, snapshot.Phase, snapshot.Score, Wire.Hash(snapshot));
}

public static class Replay
{
    public const int Version = 1;
    public const int Interval = 60;

    public static Recording Load(string file) => BoundedJson.Read<Recording>(file, 16 * 1024 * 1024);

    public static Snapshot Verify(Scenario scenario, Recording recording)
    {
        var world = new World(scenario);
        if (recording.EngineVersion != Version || recording.TickRate != World.Rate ||
            recording.ScenarioVersion != scenario.Version || recording.ScenarioHash != Wire.Hash(scenario) ||
            recording.InitialHash != Wire.Hash(world.State))
            throw new InvalidDataException("Incompatible replay header.");
        if (recording.Commands is null || recording.Commands.Length == 0 ||
            recording.Commands.Length > scenario.TimeTicks || recording.Checkpoints is null ||
            recording.Checkpoints.Length > scenario.TimeTicks / Interval + 1)
            throw new InvalidDataException("Invalid replay length.");

        world.StartOrResume();
        foreach (Command command in recording.Commands)
            if (!world.Step(command))
                throw new InvalidDataException($"Invalid replay command at tick {command.Tick}.");

        if (!world.State.Terminal) throw new InvalidDataException("Truncated replay.");
        Recording actual = world.RecordRun();
        if (actual.Result != recording.Result || actual.Score != recording.Score ||
            !actual.Checkpoints.SequenceEqual(recording.Checkpoints))
            throw new InvalidDataException("Replay checkpoint or result mismatch.");
        return world.State;
    }
}

public static class BoundedJson
{
    public static T Read<T>(string file, int byteLimit)
    {
        using var stream = File.OpenRead(file);
        if (stream.Length > byteLimit) throw new InvalidDataException("JSON file exceeds the size limit.");
        byte[] bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != -1) throw new InvalidDataException("JSON file changed during reading.");
        return JsonSerializer.Deserialize<T>(bytes, Wire.Json) ?? throw new InvalidDataException("Empty JSON.");
    }
}
