using System.Collections.Immutable;
using System.Numerics;

namespace Simulation.Core;

public sealed class World(Scenario scenario)
{
    public const int Rate = 60;
    public const float StepSeconds = 1f / Rate;
    public Scenario Scenario { get; } = scenario;
    public Snapshot State { get; private set; } = Initial(scenario);
    private readonly List<Command> commands = [];
    private readonly List<Checkpoint> checkpoints = [];
    private long lastSequence;

    private static Snapshot Initial(Scenario scenario) =>
        new(0, Phase.Ready, scenario.Start, Vector3.Zero, scenario.Points.Initial, 0, [], []);

    public void StartOrResume()
    {
        if (State.Phase is Phase.Ready or Phase.Paused)
            State = State with { Phase = Phase.Running };
    }

    public void Pause()
    {
        if (State.Phase == Phase.Running) State = State with { Phase = Phase.Paused };
    }

    public void Reset()
    {
        State = Initial(Scenario);
        commands.Clear();
        checkpoints.Clear();
        lastSequence = 0;
    }

    public bool Step(Command command)
    {
        Snapshot prior = State;
        if (prior.Phase != Phase.Running || command.Tick != prior.Tick + 1 ||
            command.Sequence <= lastSequence || !command.Input.Valid) return false;

        Vector3 velocity = Approach(prior.Velocity, command.Input.Direction() * Scenario.Speed,
            Scenario.Acceleration * StepSeconds);
        Vector3 delta = velocity * StepSeconds;
        Vector3 position = prior.Position + delta;
        var contacts = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<Incident> events = prior.Events;
        int score = prior.Score;

        void Record(Violation type, string id, int cost, string reason)
        {
            contacts.Add(id);
            if (prior.Contacts.Contains(id)) return;
            events = events.Add(new(type, command.Tick, id, prior.Position, reason, cost));
            score = Math.Max(0, score - cost);
        }

        if (!Scenario.World.Contains(Box.Around(position, Scenario.HalfSize)) ||
            position.Y < Scenario.MinHeight || position.Y > Scenario.MaxHeight)
            Record(Violation.Limit, "@limits", Scenario.Points.Limit, "Workspace or height boundary");

        foreach (Barrier barrier in Scenario.Barriers)
        {
            if (!barrier.Bounds.Crosses(prior.Position, position - prior.Position, Scenario.HalfSize) &&
                !barrier.Bounds.Overlaps(Box.Around(position, Scenario.HalfSize))) continue;
            Record(barrier.Forbidden ? Violation.Forbidden : Violation.Collision, barrier.Id,
                barrier.Forbidden ? Scenario.Points.Forbidden : Scenario.Points.Collision,
                barrier.Forbidden ? "Restricted volume" : "Obstacle contact");
        }

        if (contacts.Count > 0)
        {
            position = prior.Position;
            velocity = Vector3.Zero;
        }

        int dwell = contacts.Count == 0 && Scenario.Goal.Contains(Box.Around(position, Scenario.HalfSize)) &&
            velocity.Length() <= Scenario.GoalSpeed ? prior.Dwell + 1 : 0;
        Phase phase = Phase.Running;
        if (dwell >= Scenario.DwellTicks) phase = Phase.Completed;
        else if (command.Tick >= Scenario.TimeTicks)
        {
            Record(Violation.Timeout, "@clock", Scenario.Points.Timeout, "Time limit exceeded");
            phase = Phase.Failed;
        }

        State = new(command.Tick, phase, position, velocity, score, dwell, events, contacts.ToImmutable());
        commands.Add(command);
        lastSequence = command.Sequence;
        if (State.Tick % Replay.Interval == 0 || State.Terminal)
            checkpoints.Add(new(State.Tick, Wire.Hash(State)));
        return true;
    }

    public bool Step(Input input) => Step(new Command(State.Tick + 1, lastSequence + 1, input));

    public Recording RecordRun()
    {
        if (!State.Terminal) throw new InvalidOperationException("A recording requires a terminal run.");
        return new(Replay.Version, Rate, Scenario.Version, Wire.Hash(Scenario), Wire.Hash(Initial(Scenario)),
            commands.ToArray(), checkpoints.ToArray(), State.Phase, State.Score);
    }

    private static Vector3 Approach(Vector3 from, Vector3 to, float maximumDelta)
    {
        Vector3 difference = to - from;
        float length = difference.Length();
        return length <= maximumDelta ? to : from + difference * (maximumDelta / length);
    }
}

public sealed class FixedClock
{
    private double accumulator;
    public const int MaxCatchUp = 8;
    public double DroppedSeconds { get; private set; }

    public void Clear() => accumulator = 0;

    public int AdvanceRunningFrame(double seconds, bool runningAtStart, bool runningAtEnd, Func<bool> step) =>
        runningAtStart && runningAtEnd ? Advance(seconds, step) : 0;

    public int Advance(double seconds, Func<bool> step)
    {
        if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        double interval = 1d / World.Rate;
        accumulator += seconds;
        double cap = MaxCatchUp * interval;
        if (accumulator > cap)
        {
            DroppedSeconds += accumulator - cap;
            accumulator = cap;
        }
        int count = 0;
        while (accumulator + 1e-12 >= interval && count < MaxCatchUp)
        {
            if (!step())
            {
                Clear();
                break;
            }
            accumulator = Math.Max(0, accumulator - interval);
            count++;
        }
        return count;
    }
}
