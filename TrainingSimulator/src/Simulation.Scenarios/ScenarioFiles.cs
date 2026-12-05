using System.Numerics;
using Simulation.Core;
using Barrier = Simulation.Core.Barrier;

namespace Simulation.Scenarios;

public static class ScenarioFiles
{
    public static Scenario Load(string path)
    {
        Scenario scenario = BoundedJson.Read<Scenario>(path, 128 * 1024);
        Validate(scenario);
        return scenario;
    }

    public static void Validate(Scenario s)
    {
        static bool ValidVector(Vector3 v) =>
            Bounded(v.X, 1000) && Bounded(v.Y, 1000) && Bounded(v.Z, 1000);
        static bool Bounded(float v, float max) => float.IsFinite(v) && MathF.Abs(v) <= max;
        static bool Positive(Vector3 v) => v.X >= .001f && v.Y >= .001f && v.Z >= .001f;
        static bool ValidBox(Box b) => ValidVector(b.Min) && ValidVector(b.Max) && Positive(b.Size);
        static bool Label(string? label, int limit) => label is { Length: > 0 } &&
            label.Length <= limit && label.All(c => c is >= ' ' and <= '~');
        static bool Cost(int value) => value is >= 0 and <= 100_000;
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }

        Require(s.Version == 1 && Label(s.Name, 48) && Label(s.Objective, 100), "Invalid scenario version or text.");
        Require(ValidBox(s.World) && ValidBox(s.Goal) && s.World.Contains(s.Goal), "Invalid world or goal box.");
        Require(ValidVector(s.Start) && ValidVector(s.HalfSize) && Positive(s.HalfSize), "Invalid load.");
        Require(s.Speed is >= .01f and <= 120 && s.Acceleration is >= .01f and <= 7200 &&
            Bounded(s.GoalSpeed, s.Speed) && s.GoalSpeed >= 0, "Invalid motion parameters.");
        Require(Bounded(s.MinHeight, 1000) && Bounded(s.MaxHeight, 1000) &&
            s.MinHeight >= s.World.Min.Y + s.HalfSize.Y && s.MaxHeight <= s.World.Max.Y - s.HalfSize.Y &&
            s.MinHeight <= s.MaxHeight && s.Start.Y >= s.MinHeight && s.Start.Y <= s.MaxHeight, "Invalid heights.");
        var start = Box.Around(s.Start, s.HalfSize);
        Vector3 clearance = s.Goal.Size - 2 * s.HalfSize;
        Require(s.World.Contains(start) && clearance.X >= 0 && clearance.Y >= 0 && clearance.Z >= 0 &&
            s.Goal.Min.Y + s.HalfSize.Y <= s.MaxHeight && s.Goal.Max.Y - s.HalfSize.Y >= s.MinHeight,
            "Invalid start or unreachable goal dimensions.");
        Require(!s.Barriers.IsDefault && s.Barriers.Length <= 16, "Invalid barrier count.");
        var prior = new List<Barrier>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Barrier barrier in s.Barriers)
        {
            Require(barrier is not null && Label(barrier.Id, 24) && !barrier.Id.StartsWith('@') &&
                ids.Add(barrier.Id) && ValidBox(barrier.Bounds) && s.World.Contains(barrier.Bounds) &&
                !start.Overlaps(barrier.Bounds) && !s.Goal.Overlaps(barrier.Bounds) &&
                prior.All(b => !b.Bounds.Overlaps(barrier.Bounds)), "Invalid or intersecting barrier.");
            prior.Add(barrier!);
        }
        Require(s.TimeTicks is >= 1 and <= 36_000 && s.DwellTicks >= 1 && s.DwellTicks <= s.TimeTicks &&
            s.Points is not null && Cost(s.Points.Initial) && Cost(s.Points.Collision) &&
            Cost(s.Points.Forbidden) && Cost(s.Points.Limit) && Cost(s.Points.Timeout), "Invalid timing or scoring.");
    }
}

// Discrete route certificates ship beside the exercises. Execution uses the
// same public command interface as the keyboard and network.
public readonly record struct Leg(int Ticks, Input Input);

public static class RouteFiles
{
    public static Leg[] Load(string path) => BoundedJson.Read<Leg[]>(path, 32 * 1024);

    public static Snapshot Prove(Scenario scenario, IReadOnlyList<Leg> route)
    {
        if (route.Count is < 1 or > 512 || route.Any(l => l.Ticks < 1 || !l.Input.Valid) ||
            route.Sum(l => (long)l.Ticks) > scenario.TimeTicks)
            throw new InvalidDataException("Invalid route certificate.");
        var world = new World(scenario);
        world.StartOrResume();
        foreach (Leg leg in route)
            for (int i = 0; i < leg.Ticks; i++)
                if (!world.Step(leg.Input)) throw new InvalidDataException("Route continues past terminal state.");

        if (world.State.Phase != Phase.Completed || world.State.Events.Length != 0)
            throw new InvalidDataException("Route failed to complete without penalties.");
        return world.State;
    }

    public static Scenario LoadExercise(string scenarioPath)
    {
        Scenario scenario = ScenarioFiles.Load(scenarioPath);
        Prove(scenario, Load(Path.ChangeExtension(scenarioPath, ".route.json")));
        return scenario;
    }
}
