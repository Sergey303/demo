using System.Collections.Immutable;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Simulation.Core;

public readonly record struct Box(Vector3 Min, Vector3 Max)
{
    [JsonIgnore] public Vector3 Center => (Min + Max) / 2;
    [JsonIgnore] public Vector3 Size => Max - Min;
    public bool Contains(Box other) => Vector3.Min(other.Min, Min) == Min && Vector3.Max(other.Max, Max) == Max;

    public bool Overlaps(Box other) =>
        Min.X < other.Max.X && Max.X > other.Min.X &&
        Min.Y < other.Max.Y && Max.Y > other.Min.Y &&
        Min.Z < other.Max.Z && Max.Z > other.Min.Z;

    // Sweep the point representing the load center through the expanded obstacle.
    // Interiors are open: tangency, including a single instant at a corner, is legal.
    public bool Crosses(Vector3 start, Vector3 delta, Vector3 half)
    {
        double enter = 0, exit = 1;
        Vector3 min = Min - half, max = Max + half;
        for (int axis = 0; axis < 3; axis++)
        {
            double origin = start[axis], movement = delta[axis];
            if (movement == 0)
            {
                if (origin <= min[axis] || origin >= max[axis]) return false;
                continue;
            }
            double a = (min[axis] - origin) / movement;
            double b = (max[axis] - origin) / movement;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            if (enter >= exit) return false;
        }
        return true;
    }

    public static Box Around(Vector3 center, Vector3 half) => new(center - half, center + half);
}

public sealed record Barrier(string Id, Box Bounds, bool Forbidden);
public sealed record Weights(int Initial, int Collision, int Forbidden, int Limit, int Timeout);
public sealed record Scenario(int Version, string Name, string Objective, Box World, Vector3 Start,
    Vector3 HalfSize, Box Goal, ImmutableArray<Barrier> Barriers, float Speed, float Acceleration,
    float MinHeight, float MaxHeight, float GoalSpeed, int DwellTicks, int TimeTicks, Weights Points);

public enum Phase { Ready, Running, Paused, Completed, Failed }
public enum Violation { Collision, Forbidden, Limit, Timeout }
public readonly record struct Input(int X, int Y, int Z)
{
    [JsonIgnore] public bool Valid => X is >= -1 and <= 1 && Y is >= -1 and <= 1 && Z is >= -1 and <= 1;
    public Vector3 Direction()
    {
        Vector3 value = new(X, Y, Z);
        return value.LengthSquared() > 1 ? Vector3.Normalize(value) : value;
    }
}

public readonly record struct Command(int Tick, long Sequence, Input Input);
public sealed record Incident(Violation Type, int Tick, string Object, Vector3 Position, string Reason, int Penalty);
public sealed record Snapshot(int Tick, Phase Phase, Vector3 Position, Vector3 Velocity, int Score,
    int Dwell, ImmutableArray<Incident> Events, ImmutableArray<string> Contacts)
{
    [JsonIgnore] public bool Terminal => Phase is Phase.Completed or Phase.Failed;
}

public static class Wire
{
    public static readonly JsonSerializerOptions Json = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            IncludeFields = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            RespectRequiredConstructorParameters = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            MaxDepth = 24
        };
        options.Converters.Add(new VectorJson());
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }

    public static string Hash<T>(T value) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value, Json)));
}

internal sealed class VectorJson : JsonConverter<Vector3>
{
    public override Vector3 Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray) throw new JsonException("Expected [x,y,z].");
        var result = new Vector3();
        for (int axis = 0; axis < 3; axis++)
        {
            if (!reader.Read() || reader.TokenType != JsonTokenType.Number || !reader.TryGetSingle(out float value) ||
                !float.IsFinite(value)) throw new JsonException("Expected a finite coordinate.");
            result[axis] = value;
        }
        if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray) throw new JsonException("Expected three coordinates.");
        return result;
    }

    public override void Write(Utf8JsonWriter writer, Vector3 value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        writer.WriteNumberValue(value.X);
        writer.WriteNumberValue(value.Y);
        writer.WriteNumberValue(value.Z);
        writer.WriteEndArray();
    }
}
