namespace Simulation.Core;

public static class GoalMarker
{
    public static Box? Pad(Scenario scenario)
    {
        Box room = scenario.World;
        Box goal = scenario.Goal;
        float loadBottom = Box.Around(scenario.Start, scenario.HalfSize).Min.Y;
        float height = MathF.Min(.05f, room.Size.Y / 10);
        float top = MathF.Min(room.Min.Y + height, loadBottom);
        if (top <= room.Min.Y) return null;

        return new(new(goal.Min.X, room.Min.Y, goal.Min.Z),
            new(goal.Max.X, top, goal.Max.Z));
    }

    public static IEnumerable<Box> Posts(Scenario scenario)
    {
        Box goal = scenario.Goal;
        // Validated goals are inside the room, so the goal bounds limit all three axes.
        float width = MathF.Min(.045f, goal.Size.X / 16);
        float depth = MathF.Min(.045f, goal.Size.Z / 16);
        // Anchor the outer faces at the edges so the centers are inset by half the thickness.
        (float Min, float Max)[] xEdges = [(goal.Min.X, goal.Min.X + width), (goal.Max.X - width, goal.Max.X)];
        (float Min, float Max)[] zEdges = [(goal.Min.Z, goal.Min.Z + depth), (goal.Max.Z - depth, goal.Max.Z)];
        foreach (var x in xEdges)
            foreach (var z in zEdges)
                yield return new(new(x.Min, goal.Min.Y, z.Min), new(x.Max, goal.Max.Y, z.Max));
    }
}
