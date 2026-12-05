using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Simulation.Core;
using Simulation.Scenarios;
using Vector3 = System.Numerics.Vector3;

namespace Simulation.OpenGL;

internal sealed class TrainingWindow(NativeWindowSettings settings, Scenario scenario,
    string? smokePath, string? replayPath, Peer? peer) : GameWindow(GameWindowSettings.Default, settings)
{
    private readonly World world = new(scenario);
    private readonly FixedClock clock = new();
    private readonly List<object> frames = [];
    private Scene? scene;
    private Reply? remote;
    private bool driving;
    private bool saved;
    private int smokeStage;
    private Vector2i originalSmokeSize;
    private int resizeWait;
    private double pollTime;
    private float yaw = .55f, pitch = .85f, zoom = 1;
    private string glVersion = "", renderer = "", vendor = "", shader = "";

    public bool SmokePassed { get; private set; }

    private Snapshot State => remote?.State ?? world.State;

    protected override void OnLoad()
    {
        base.OnLoad();
        VSync = smokePath is null ? VSyncMode.On : VSyncMode.Off;
        glVersion = GL.GetString(StringName.Version) ?? throw new InvalidOperationException("No GL version.");
        renderer = GL.GetString(StringName.Renderer) ?? throw new InvalidOperationException("No GL renderer.");
        vendor = GL.GetString(StringName.Vendor) ?? "";
        shader = GL.GetString(StringName.ShadingLanguageVersion) ?? "";
        Console.WriteLine($"OpenGL {glVersion} | {vendor} | {renderer} | GLSL {shader}");
        scene = new Scene();
        if (peer is not null)
        {
            remote = peer.Send().GetAwaiter().GetResult();
            if (remote.ScenarioHash != Wire.Hash(scenario)) throw new InvalidDataException("Server uses a different exercise.");
        }
        if (smokePath is not null)
        {
            // Require a fresh destination so previous output cannot be misread as a new pass.
            if (Directory.Exists(smokePath) && Directory.EnumerateFileSystemEntries(smokePath).Any())
                throw new IOException("Smoke output directory must be empty.");
            Directory.CreateDirectory(smokePath);
        }
    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);
        if (smokePath is not null) return;
        KeyboardState keys = KeyboardState;
        if (keys.IsKeyPressed(Keys.Escape)) Close();
        // A start or resume takes effect at this update boundary.
        bool runningAtStart = State.Phase == Phase.Running;
        if (keys.IsKeyPressed(Keys.Enter))
        {
            Toggle();
            runningAtStart = false;
        }
        if (keys.IsKeyPressed(Keys.P) && (driving || (peer is null && (State.Phase is Phase.Running or Phase.Paused))))
        {
            Toggle();
            runningAtStart = false;
        }
        if (keys.IsKeyPressed(Keys.R) && peer is null) ResetExercise();
        if (keys.IsKeyPressed(Keys.C)) ResetCamera();
        float time = (float)Math.Min(args.Time, .1);
        Orbit(Axis(Keys.Right, Keys.Left) * time, Axis(Keys.Up, Keys.Down) * time,
            Axis(Keys.Minus, Keys.Equal) * time);
        if (peer is not null && !driving)
        {
            pollTime += args.Time;
            if (pollTime >= .1)
            {
                remote = peer.Send().GetAwaiter().GetResult();
                pollTime = 0;
            }
        }
        else
        {
            Input input = new(Axis(Keys.D, Keys.A), Axis(Keys.E, Keys.Q), Axis(Keys.S, Keys.W));
            if (peer is null)
                clock.AdvanceRunningFrame(args.Time, runningAtStart, State.Phase == Phase.Running, () => Step(input));
            else if (State.Phase == Phase.Running)
                clock.Advance(args.Time, () => Step(input));
        }
        SaveIfTerminal();
    }

    private int Axis(Keys positive, Keys negative) =>
        (KeyboardState.IsKeyDown(positive) ? 1 : 0) - (KeyboardState.IsKeyDown(negative) ? 1 : 0);

    private bool Step(Input input)
    {
        if (peer is null) return world.Step(input);
        if (remote is null || remote.State.Terminal) return false;
        remote = peer.Send(new(remote.State.Tick + 1, remote.Ack + 1, input)).GetAwaiter().GetResult();
        return remote.Accepted;
    }

    private void Toggle()
    {
        if (peer is not null) driving = !driving;
        else if (world.State.Phase == Phase.Running) world.Pause();
        else world.StartOrResume();
        clock.Clear();
    }

    private void ResetExercise()
    {
        world.Reset();
        clock.Clear();
        saved = false;
    }

    private void ResetCamera() => (yaw, pitch, zoom) = (.55f, .85f, 1);

    private void Orbit(float horizontal, float vertical, float distance)
    {
        yaw = MathF.IEEERemainder(yaw + horizontal, 2 * MathF.PI);
        pitch = Math.Clamp(pitch + vertical, .15f, 1.48f);
        zoom = Math.Clamp(zoom + distance, .55f, 2f);
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);
        Vector2i size = FramebufferSize;
        if (scene is null || size.X <= 0 || size.Y <= 0) return;
        if (smokePath is not null) RunSmoke(size);
        else Render(size);
        SwapBuffers();
    }

    private void Render(Vector2i size)
    {
        float span = scenario.World.Size.Length();
        Vector3 center = scenario.World.Center with { Y = scenario.World.Min.Y + scenario.World.Size.Y * .25f };
        Vector3 offset = new(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch));
        float aspect = (float)size.X / size.Y;
        float distance = span * zoom / MathF.Min(1, aspect);
        Matrix4x4 camera = Matrix4x4.CreateLookAt(center + offset * distance, center, Vector3.UnitY);
        scene!.Begin(size.X, size.Y, camera, Transforms.RoomPerspective(aspect, span, distance));
        scene.DrawWorld(scenario, State);
        DrawHud(size);
        Scene.Check("scene and HUD");
    }

    private void DrawHud(Vector2i size)
    {
        Snapshot state = State;
        var text = new PixelText(size.X, size.Y);
        int scale = size.X >= 950 ? 2 : 1;
        text.Quad(0, 0, size.X, 68, .07f);
        text.Line(scenario.Name, 10, 7, 2);
        text.Line(scenario.Objective, 10, 27, scale);
        string stats = FormattableString.Invariant(
            $"{state.Phase}   {state.Tick / (double)World.Rate:F1}/{scenario.TimeTicks / (double)World.Rate:F1} S   SCORE {state.Score}   SPEED {state.Velocity.Length():F2}   HEIGHT {state.Position.Y:F2}   ERRORS {remote?.IncidentCount ?? state.Events.Length}");
        text.Line(stats, 10, 47, scale);
        text.Quad(0, size.Y - 68, size.X, 68, .07f);
        text.Line("WASD MOVE   Q/E DOWN/UP   ARROWS ORBIT   +/- ZOOM   C CAMERA   ESC EXIT", 10, size.Y - 60, scale);
        string controls = peer is not null ? driving ? "LINK ACTIVE  ENTER RELEASE CONTROL" : "LINK WATCHING  ENTER DRIVE"
            : "ENTER START/RESUME   P PAUSE   R RESET";
        text.Line(controls, 10, size.Y - 40, scale);
        Incident? last = state.Events.LastOrDefault();
        string feedback = last is null ? "NO PENALTIES" :
            $"! {last.Type}: {last.Object}  -{last.Penalty} POINTS  TICK {last.Tick}";
        if (state.Terminal && peer is null)
        {
            string counts = string.Join("  ", Enum.GetValues<Violation>().Select(kind =>
                $"{kind} {state.Events.Count(e => e.Type == kind)}"));
            text.Line($"RESULT {state.Score}/{scenario.Points.Initial}   {counts}", 10, size.Y - 40, scale);
        }
        text.Line(feedback, 10, size.Y - 20, scale);
        scene!.Hud(text.Build());
        Title = $"{scenario.Name} | {stats}";
    }

    private void SaveIfTerminal()
    {
        if (replayPath is null || saved || !world.State.Terminal) return;
        File.WriteAllText(replayPath, JsonSerializer.Serialize(world.RecordRun(), Wire.Json));
        saved = true;
        Console.WriteLine($"Saved terminal replay to {replayPath}");
    }

    private void RunSmoke(Vector2i size)
    {
        switch (smokeStage++)
        {
            case 0:
                originalSmokeSize = size;
                Probe(size);
                Render(size);
                Capture("ready", size);
                Toggle();
                for (int i = 0; i < 80; i++) Step(new(1, 0, 0));
                Require(State.Events.Length == 1 && State.Events[0].Type == Violation.Collision, "Expected one collision episode.");
                Toggle();
                Snapshot paused = State;
                Require(!Step(new(1, 0, 0)) && State == paused, "Paused state changed.");
                break;
            case 1:
                Render(size);
                Capture("collision-paused", size);
                ResetExercise();
                Orbit(-.8f, .22f, .12f);
                ClientSize = new Vector2i(800, 560);
                Toggle();
                foreach (Leg leg in RouteFiles.Load(Path.Combine(AppContext.BaseDirectory, "scenarios", "basic.route.json")))
                    for (int i = 0; i < leg.Ticks; i++) Require(Step(leg.Input), "Smoke route command rejected.");
                Require(State.Phase == Phase.Completed && State.Score == 100, "Expected completed scripted session.");
                break;
            default:
                if (size == originalSmokeSize)
                {
                    Require(++resizeWait < 300, "Expected framebuffer resize.");
                    Render(size);
                    break;
                }
                Render(size);
                Capture("completed", size);
                Recording record = world.RecordRun();
                Require(Wire.Hash(Replay.Verify(scenario, record)) == Wire.Hash(State), "Replay differs.");
                File.WriteAllText(Path.Combine(smokePath!, "session.replay.json"), JsonSerializer.Serialize(record, Wire.Json));
                File.WriteAllText(Path.Combine(smokePath!, "report.json"), JsonSerializer.Serialize(new
                {
                    glVersion, renderer, vendor, shader, matrixDepthProbe = "PASS", frames
                }, Wire.Json));
                SmokePassed = true;
                Console.WriteLine($"GL smoke PASS: {smokePath}");
                Close();
                break;
        }
    }

    private void Probe(Vector2i size)
    {
        // Analytic perspective at 60 degrees and aspect one: view (±1/√3,
        // 0 or 1/√3, -2) projects to (±.5, 0 or .5). A further cube
        // on the red ray is drawn last and must fail the depth test.
        float unit = 1 / MathF.Sqrt(3);
        scene!.Begin(size.X, size.Y, Matrix4x4.CreateTranslation(-1, 0, 0), Transforms.Perspective(1, .5f, 10));
        scene.DrawBox(new(1 + unit, 0, -2), new(.35f), Vector3.UnitX);
        scene.DrawBox(new(1 + 2 * unit, 0, -4), new(.5f), Vector3.UnitY);
        scene.DrawBox(new(1 - unit, unit, -2), new(.35f), Vector3.UnitZ);
        byte[] pixels = ReadPixels(size);
        int a = (size.Y / 2 * size.X + size.X * 3 / 4) * 3;
        int b = (size.Y * 3 / 4 * size.X + size.X / 4) * 3;
        Require(pixels[a] > 120 && pixels[a + 1] == 0 && pixels[a + 2] == 0 &&
            pixels[b] == 0 && pixels[b + 1] == 0 && pixels[b + 2] > 120, "Shader transform/depth pixel probe failed.");
        Capture("shader-depth-probe", size, pixels);
    }

    private static byte[] ReadPixels(Vector2i size)
    {
        var pixels = new byte[checked(size.X * size.Y * 3)];
        GL.ReadBuffer(ReadBufferMode.Back);
        GL.PixelStore(PixelStoreParameter.PackAlignment, 1);
        GL.ReadPixels(0, 0, size.X, size.Y, PixelFormat.Rgb, PixelType.UnsignedByte, pixels);
        Scene.Check("framebuffer readback");
        return pixels;
    }

    private void Capture(string name, Vector2i size, byte[]? pixels = null)
    {
        pixels ??= ReadPixels(size);
        int distinct = Enumerable.Range(0, pixels.Length / 3).Select(i => i * 3)
            .Select(i => pixels[i] << 16 | pixels[i + 1] << 8 | pixels[i + 2]).Distinct().Take(8).Count();
        Require(distinct >= (name == "shader-depth-probe" ? 3 : 8), $"Framebuffer lacks expected color variation: {name}.");
        string filename = name + ".ppm";
        using var file = File.Create(Path.Combine(smokePath!, filename));
        file.Write(Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"P6\n{size.X} {size.Y}\n255\n")));
        int stride = size.X * 3;
        for (int row = size.Y - 1; row >= 0; row--) file.Write(pixels, row * stride, stride);
        file.Flush();
        file.Close();
        string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(smokePath!, filename))));
        ReplayResult snapshot = ReplayResult.FromSnapshot(State);
        frames.Add(new
        {
            filename, width = size.X, height = size.Y, sha256 = hash,
            snapshot.Tick, phase = snapshot.Phase.ToString(), snapshot.Score, snapshotHash = snapshot.Hash
        });
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    protected override void OnUnload()
    {
        scene?.Dispose();
        base.OnUnload();
    }
}
