using System.Diagnostics;
using System.Numerics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Simulation.Core;
using Barrier = Simulation.Core.Barrier;
using Simulation.Scenarios;

namespace Simulation.Tests;

public static class Checks
{
    private static string PathFor(string name) => Path.Combine(AppContext.BaseDirectory, "scenarios", name + ".json");
    private static Scenario Exercise(string name = "basic") => RouteFiles.LoadExercise(PathFor(name));
    private static Leg[] Route(string name = "basic") => RouteFiles.Load(PathFor(name + ".route"));

    private static void Check(bool condition, string detail)
    {
        if (!condition) throw new InvalidOperationException(detail);
    }

    private static void Near(float expected, float actual) =>
        Check(MathF.Abs(expected - actual) <= .0001f, $"Expected {expected}, got {actual}.");

    private static void Invalid(Action action)
    {
        try { action(); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("Expected InvalidDataException.");
    }

    public static void TS01()
    {
        var child = Transforms.Model(new(0, -2, 0), new(2)) * Transforms.Hoist(new(2, 1, -4), 5);
        Vector3 world = Vector3.Transform(new(.5f, .5f, .5f), child);
        Check(world == new Vector3(3, 4, -3), "Parent/local order.");
        var view = Matrix4x4.CreateLookAt(new(3, 4, 2), new(3, 4, -3), Vector3.UnitY);
        Check(Vector3.Transform(world, view) == new Vector3(0, 0, -5), "View coordinates.");
        var lens = Transforms.Perspective(2, 1, 11);
        Vector4 clip = Vector4.Transform(new Vector4(2, 1, -5, 1), lens);
        Near(MathF.Sqrt(3), clip.X);
        Near(MathF.Sqrt(3), clip.Y);
        Near(3.8f, clip.Z);
        Near(5, clip.W);
        Near(.76f, clip.Z / clip.W);
        Near(-1, Vector4.Transform(new Vector4(0, 0, -1, 1), lens).Z);
        Near(11, Vector4.Transform(new Vector4(0, 0, -11, 1), lens).Z);
        float[] upload = Transforms.Upload(child);
        Check(upload[12] == 2 && upload[13] == 3 && upload[14] == -4, "GLSL fourth column.");

        Scenario tiny = Exercise() with
        {
            World = new(Vector3.Zero, new(.004f)),
            Goal = new(Vector3.Zero, new(.004f)),
            Start = new(.002f),
            HalfSize = new(.001f),
            MinHeight = .001f,
            MaxHeight = .003f,
            DwellTicks = 1,
            Barriers = []
        };
        DirectoryInfo directory = Directory.CreateTempSubdirectory("training-tiny-");
        try
        {
            string path = Path.Combine(directory.FullName, "tiny.json");
            File.WriteAllText(path, JsonSerializer.Serialize(tiny, Wire.Json));
            File.WriteAllText(Path.ChangeExtension(path, ".route.json"),
                JsonSerializer.Serialize(new Leg[] { new(1, default) }, Wire.Json));
            Scenario loaded = RouteFiles.LoadExercise(path);
            float span = loaded.World.Size.Length();
            float distance = span * .55f;
            Check(distance + 4 * span < .05f, "Fixture must fall below the former fixed near plane.");
            Matrix4x4 tinyLens = Transforms.RoomPerspective(1, span, distance);
            Check(Transforms.Upload(tinyLens).All(float.IsFinite), "Tiny room projection must be finite.");
            Vector4 target = Vector4.Transform(new Vector4(0, 0, -distance, 1), tinyLens);
            Check(target.W > 0 && MathF.Abs(target.Z) < target.W, "Tiny room center was clipped.");
            Box load = Box.Around(loaded.Start, loaded.HalfSize);
            Box pad = GoalMarker.Pad(loaded) ?? throw new InvalidOperationException("Missing tiny goal pad.");
            Box[] posts = GoalMarker.Posts(loaded).ToArray();
            Check(posts.Length == 4 && pad.Min.Y == loaded.World.Min.Y, "Expected a floor pad and four goal posts.");
            foreach (Box marker in posts.Prepend(pad))
            {
                // Check the bounds of the centered unit cube that Scene draws.
                Box drawn = Box.Around(marker.Center, marker.Size / 2);
                Check(marker.Size.X > 0 && marker.Size.Y > 0 && marker.Size.Z > 0 &&
                    loaded.World.Contains(drawn), "Tiny goal marker must fit inside the room.");
                Check(!drawn.Overlaps(load), "Tiny goal marker must leave the load clear.");
            }
            Check(MathF.Abs(pad.Size.Y - .0004f) < .000001f && pad.Max.Y < load.Min.Y,
                "Tiny goal pad must scale to the room and sit below the load.");
            Scenario lowLoad = loaded with { Start = loaded.Start with { Y = .0011f } };
            Box lowPad = GoalMarker.Pad(lowLoad) ?? throw new InvalidOperationException("Missing clearance-limited pad.");
            Check(lowPad.Max.Y > lowPad.Min.Y && lowPad.Max.Y <= Box.Around(lowLoad.Start, lowLoad.HalfSize).Min.Y,
                "Goal pad must fit below the starting load.");
            Scenario floorLoad = loaded with { Start = loaded.Start with { Y = .001f } };
            Box? floorPad = GoalMarker.Pad(floorLoad);
            Check(!floorPad.HasValue, "Omit the goal pad when the load touches the floor.");
        }
        finally { directory.Delete(recursive: true); }

        foreach (string name in new[] { "basic", "aisle", "restricted" })
        {
            Scenario standard = Exercise(name);
            Box pad = GoalMarker.Pad(standard) ?? throw new InvalidOperationException($"Missing {name} goal pad.");
            Near(.05f, pad.Size.Y);
            Check(standard.World.Contains(pad) && pad.Min.Y == standard.World.Min.Y &&
                pad.Min.X == standard.Goal.Min.X && pad.Max.X == standard.Goal.Max.X &&
                pad.Min.Z == standard.Goal.Min.Z && pad.Max.Z == standard.Goal.Max.Z,
                "Standard pad must cover the goal footprint at floor level.");
            Box[] posts = GoalMarker.Posts(standard).ToArray();
            Check(posts.Length == 4, "Expected four standard goal posts.");
            foreach (Box post in posts)
            {
                Near(.045f, post.Size.X);
                Near(.045f, post.Size.Z);
                Near(1, post.Size.Y);
                Check(standard.World.Contains(post) && standard.Goal.Contains(post) &&
                    post.Min.Y == standard.Goal.Min.Y && post.Max.Y == standard.Goal.Max.Y,
                    "Standard goal posts must span the goal height within its bounds.");
            }
        }
    }

    public static void TS02()
    {
        Input[] inputs = Route().SelectMany(leg => Enumerable.Repeat(leg.Input, leg.Ticks)).ToArray();
        Recording Run(double[] frames)
        {
            var world = new World(Exercise());
            world.StartOrResume();
            var clock = new FixedClock();
            for (int i = 0; !world.State.Terminal && i < 10_000; i++)
                clock.Advance(frames[i % frames.Length], () => !world.State.Terminal && world.Step(inputs[world.State.Tick]));
            Check(clock.DroppedSeconds == 0, "Unexpected overload.");
            return world.RecordRun();
        }

        string baseline = Wire.Hash(Run([1d / 60]));
        foreach (double[] schedule in new[] { new[] { 1d/30 }, new[] { 1d/144 }, new[] { .007, .011, .036 } })
            Check(Wire.Hash(Run(schedule)) == baseline, "Render cadence changed recording.");
        var overload = new FixedClock();
        Check(overload.Advance(1, () => true) == 8 && overload.DroppedSeconds > .86, "Catch-up cap.");
        Check(overload.Advance(0, () => true) == 0, "Dropped time was simulated later.");
    }

    public static void TS03()
    {
        Scenario scenario = Exercise();
        Invalid(() => ScenarioFiles.Validate(scenario with { Speed = float.NaN }));
        Invalid(() => ScenarioFiles.Validate(scenario with { Acceleration = float.PositiveInfinity }));
        Invalid(() => ScenarioFiles.Validate(scenario with { HalfSize = new(-1) }));
        Invalid(() => ScenarioFiles.Validate(scenario with { Start = Vector3.Zero, MinHeight = 0 }));
        var world = new World(scenario);
        world.StartOrResume();
        Check(!world.Step(new Input(2, 0, 0)) && world.State.Tick == 0, "Invalid input changed state.");
        for (int i = 0; i < 200; i++)
        {
            world.Step(new Input(-1, 1, -1));
            Check(scenario.World.Contains(Box.Around(world.State.Position, scenario.HalfSize)) &&
                world.State.Position.Y <= scenario.MaxHeight && world.State.Velocity.Length() <= 3.00001f, "World or speed bound.");
        }
        Check(world.State.Events.Any(e => e.Type == Violation.Limit), "Missing limit incident.");
        Invalid(() => ScenarioFiles.Validate(scenario with { Start = new(0, 1, 0) }));
        foreach (Input input in new[] { new Input(-1,0,0), new(1,0,0), new(0,-1,0), new(0,1,0), new(0,0,-1), new(0,0,1) })
        {
            var boundary = new World(scenario with { Start = new(0,1,0), Barriers = [] });
            boundary.StartOrResume();
            for (int i = 0; i < 200; i++) boundary.Step(input);
            Snapshot state = boundary.State;
            Check(scenario.World.Contains(Box.Around(state.Position, scenario.HalfSize)) &&
                state.Position.Y >= scenario.MinHeight && state.Position.Y <= scenario.MaxHeight &&
                state.Events is [{ Type: Violation.Limit }], "An axis boundary was missed.");
        }

        var accelerating = new World(scenario with { Acceleration = 30 });
        accelerating.StartOrResume();
        accelerating.Step(new Input(0,0,-1));
        Near(-.5f, accelerating.State.Velocity.Z);
        accelerating.Step(default(Input));
        Near(0, accelerating.State.Velocity.Z);
    }

    public static void TS04()
    {
        var box = new Box(Vector3.Zero, Vector3.One);
        Check(!box.Overlaps(new(Vector3.One, new(2))), "Touching is legal.");
        Check(box.Overlaps(new(new(.5f), new(2))), "Overlap missed.");
        Check(!box.Crosses(new(-2, -1, 0), new(5, 0, 0), Vector3.Zero), "Separated sweep.");
        Check(!box.Crosses(new(-1, 1, .5f), new(2, -2, 0), Vector3.Zero), "Corner tangency.");
        Check(box.Crosses(new(-100, .5f, .5f), new(200, 0, 0), Vector3.Zero), "High-speed crossing missed.");
        Check(box.Crosses(new(.5f), Vector3.Zero, Vector3.Zero), "Initial overlap missed.");
    }

    public static void TS05()
    {
        foreach (string fixture in new[] { "basic", "restricted" })
        {
            var world = new World(Exercise(fixture));
            world.StartOrResume();
            for (int i = 0; i < 100; i++) world.Step(new Input(1, 0, 0));
            Barrier barrier = world.Scenario.Barriers[0];
            Check(world.State.Position.X + world.Scenario.HalfSize.X <= barrier.Bounds.Min.X, "Tunnelled through barrier.");
            Check(world.State.Events is [{ Type: var type }] && type ==
                (barrier.Forbidden ? Violation.Forbidden : Violation.Collision), "Wrong episode or incident type.");
            world.Step(new Input(-1, 0, 0));
            for (int i = 0; i < 5; i++) world.Step(new Input(1, 0, 0));
            Check(world.State.Events.Length == 2, "Recontact must create a separate episode.");
        }

        Scenario fast = Exercise() with
        {
            Speed = 120,
            Acceleration = 7200,
            Barriers = [new("Thin slab", new(new(-3.5f, 0, -1), new(-3.45f, 2, 1)), false)]
        };
        ScenarioFiles.Validate(fast);
        var sweep = new World(fast);
        sweep.StartOrResume();
        sweep.Step(new Input(1, 0, 0));
        Check(sweep.State.Position == fast.Start && sweep.State.Events is [{ Object: "Thin slab" }],
            "A single high-speed tick tunnelled through the slab.");
    }

    public static void TS06()
    {
        foreach ((string name, int tick) in new[] { ("basic", 310), ("aisle", 190), ("restricted", 310) })
        {
            Snapshot state = RouteFiles.Prove(Exercise(name), Route(name));
            Check(state.Phase == Phase.Completed && state.Score == 100 && state.Tick == tick && state.Dwell == 30, "Golden result differs.");
        }
        Leg[] alternate = [new(60, new(0,0,-1)), new(160, new(1,0,0)), new(60, new(0,0,1)), new(30, default)];
        Check(RouteFiles.Prove(Exercise("restricted"), alternate).Tick == 310, "Alternative route.");
        var scenario = Exercise() with { Start = new(3.4f, 1, 0) };
        var world = new World(scenario);
        world.StartOrResume();
        for (int i = 0; i < 40; i++) world.Step(default(Input));
        Check(world.State.Dwell == 0 && world.State.Phase == Phase.Running, "Center-only target hit.");
    }

    public static void TS07()
    {
        Scenario s = Exercise();
        var world = new World(s with { TimeTicks = 80, Points = s.Points with { Initial = 12 } });
        world.StartOrResume();
        for (int i = 0; i < 80; i++) world.Step(new Input(1, 0, 0));
        Snapshot terminal = world.State;
        Check(terminal.Phase == Phase.Failed && terminal.Score == 0 && terminal.Tick == 80 &&
            terminal.Events.Select(i => i.Penalty).SequenceEqual([10, 35]), "Penalty/timeout result.");
        Check(!world.Step(default(Input)) && world.State == terminal, "Terminal state changed.");
    }

    public static void TS08()
    {
        var world = new World(Exercise());
        string initial = Wire.Hash(world.State);
        world.StartOrResume();
        world.Step(new Input(0, 0, 1));
        world.Pause();
        Snapshot paused = world.State;
        Check(!world.Step(default(Input)) && world.State == paused, "Pause moved state.");
        world.StartOrResume();
        Check(world.Step(default(Input)) && world.State.Tick == 2, "Resume lost tick.");
        world.Reset();
        Check(Wire.Hash(world.State) == initial, "Reset differs.");
        world.StartOrResume();
        Check(world.Step(new Command(1, 1, default)), "Reset kept previous sequence.");

        world.Reset();
        var clock = new FixedClock();
        double tick = 1d / World.Rate;
        bool Move() => world.Step(new Input(0, 0, -1));
        foreach (Phase inactive in new[] { Phase.Ready, Phase.Paused })
        {
            Snapshot before = world.State;
            Check(before.Phase == inactive, "Unexpected phase before transition.");
            world.StartOrResume();
            Check(clock.AdvanceRunningFrame(.25, before.Phase == Phase.Running, world.State.Phase == Phase.Running, Move) == 0
                && world.State == (before with { Phase = Phase.Running }) && clock.DroppedSeconds == 0,
                "Start/resume frame charged inactive time or applied movement.");
            Check(clock.AdvanceRunningFrame(tick / 2, true, true, Move) == 0
                && world.State.Tick == before.Tick, "Inactive time leaked into the accumulator.");
            Check(clock.AdvanceRunningFrame(tick / 2, true, true, Move) == 1
                && world.State.Tick == before.Tick + 1 && world.State.Position != before.Position,
                "Running frames failed to accumulate and apply movement.");
            world.Pause();
            clock.Clear();
        }
    }

    public static void TS09()
    {
        Scenario s = Exercise();
        var world = new World(s);
        world.StartOrResume();
        foreach (Leg leg in Route())
            for (int i = 0; i < leg.Ticks; i++) world.Step(leg.Input);
        Recording record = JsonSerializer.Deserialize<Recording>(JsonSerializer.Serialize(world.RecordRun(), Wire.Json), Wire.Json)!;
        Check(Wire.Hash(Replay.Verify(s, record)) == Wire.Hash(world.State), "Replay differs.");
        Invalid(() => Replay.Verify(s, record with { EngineVersion = 99 }));
        Invalid(() => Replay.Verify(s, record with { Commands = record.Commands[..^1] }));
        Invalid(() => Replay.Verify(s, record with { Score = 42 }));
        Checkpoint[] checkpoints = (Checkpoint[])record.Checkpoints.Clone();
        checkpoints[^1] = checkpoints[^1] with { Hash = record.InitialHash };
        Invalid(() => Replay.Verify(s, record with { Checkpoints = checkpoints }));
        record.Commands[1] = record.Commands[0];
        Invalid(() => Replay.Verify(s, record));
    }

    public static async Task TS10(Action<string>? measurement = null)
    {
        await using var server = new Authority(Exercise(), 0);
        await Network(server.Port, measurement);
    }

    public static async Task Network(int port, Action<string>? measurement = null)
    {
        using var first = new Peer(port);
        using (var second = new Peer(port))
        {
            Check((await second.Send()).State.Tick == 0, "Initial observer tick.");
            var command = new Command(1, 1, new(0,0,1));
            long start = Stopwatch.GetTimestamp();
            Reply[] race = await Task.WhenAll(first.Send(command), second.Send(command));
            measurement?.Invoke($"One concurrent loopback exchange pair: {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F3} ms.");
            Check(race.Count(r => r.Accepted) == 1 && race.All(r => r.Ack == 1 && r.State.Tick == 1), "Duplicate race.");
            foreach (Command rejected in new[] { command, new(3,2,default), new(2,2,new(9,0,0)), new(2,7,default) })
            {
                Reply reply = await second.Send(rejected);
                Check(!reply.Accepted && reply.State.Tick == 1 && reply.Ack == 1, "Rejected command mutated state.");
            }
        }
        Reply next = await first.Send(new(2,2,default));
        using (var malformed = new TcpClient())
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await malformed.ConnectAsync(IPAddress.Loopback, port, deadline.Token);
            using NetworkStream stream = malformed.GetStream();
            await stream.WriteAsync(new byte[4], deadline.Token);
            Check(await stream.ReadAsync(new byte[1], deadline.Token) == 0, "Invalid frame was not disconnected.");
        }
        using var reconnect = new Peer(port);
        Reply synced = await reconnect.Send();
        Check(next.Accepted && synced.Ack == 2 && Wire.Hash(next.State) == Wire.Hash(synced.State), "Reconnect state differs.");
    }
}
