using System.Numerics;
using OpenTK.Graphics.OpenGL4;
using Simulation.Core;
using Barrier = Simulation.Core.Barrier;

namespace Simulation.OpenGL;

internal sealed class Scene : IDisposable
{
    private const string Vertex = """
        #version 330 core
        layout(location=0) in vec4 vertex;
        uniform mat4 model;
        uniform mat4 view;
        uniform mat4 projection;
        out float shade;
        void main() {
            gl_Position = projection * view * model * vec4(vertex.xyz, 1.0);
            shade = vertex.w;
        }
        """;
    private const string Fragment = """
        #version 330 core
        in float shade;
        uniform vec3 tint;
        out vec4 color;
        void main() { color = vec4(tint * shade, 1.0); }
        """;

    private readonly int program, cube, cubeBuffer, overlay, overlayBuffer;
    private readonly int model, view, projection, tint;

    public Scene()
    {
        program = Link();
        model = GL.GetUniformLocation(program, "model");
        view = GL.GetUniformLocation(program, "view");
        projection = GL.GetUniformLocation(program, "projection");
        tint = GL.GetUniformLocation(program, "tint");
        (cube, cubeBuffer) = VertexArray();
        float[] vertices = CubeVertices();
        GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * sizeof(float), vertices, BufferUsageHint.StaticDraw);
        (overlay, overlayBuffer) = VertexArray();
        GL.UseProgram(program);
        Check("shader and mesh setup");
    }

    private static int Link()
    {
        int vertex = Compile(ShaderType.VertexShader, Vertex);
        try
        {
            int fragment = Compile(ShaderType.FragmentShader, Fragment);
            try
            {
                int handle = GL.CreateProgram();
                GL.AttachShader(handle, vertex);
                GL.AttachShader(handle, fragment);
                GL.LinkProgram(handle);
                GL.GetProgram(handle, GetProgramParameterName.LinkStatus, out int ok);
                if (ok != 0) return handle;
                string log = GL.GetProgramInfoLog(handle);
                GL.DeleteProgram(handle);
                throw new InvalidOperationException("GLSL link: " + log);
            }
            finally { GL.DeleteShader(fragment); }
        }
        finally { GL.DeleteShader(vertex); }
    }

    private static int Compile(ShaderType type, string source)
    {
        int shader = GL.CreateShader(type);
        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);
        GL.GetShader(shader, ShaderParameter.CompileStatus, out int ok);
        if (ok != 0) return shader;
        string log = GL.GetShaderInfoLog(shader);
        GL.DeleteShader(shader);
        throw new InvalidOperationException($"GLSL {type}: {log}");
    }

    private static (int, int) VertexArray()
    {
        int vao = GL.GenVertexArray(), vbo = GL.GenBuffer();
        GL.BindVertexArray(vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
        GL.VertexAttribPointer(0, 4, VertexAttribPointerType.Float, false, 4 * sizeof(float), 0);
        GL.EnableVertexAttribArray(0);
        return (vao, vbo);
    }

    private static float[] CubeVertices()
    {
        var values = new List<float>();
        Vector3[] corners =
        [
            new(-.5f,-.5f,-.5f), new(.5f,-.5f,-.5f), new(.5f,.5f,-.5f), new(-.5f,.5f,-.5f),
            new(-.5f,-.5f,.5f), new(.5f,-.5f,.5f), new(.5f,.5f,.5f), new(-.5f,.5f,.5f)
        ];
        void Face(int a, int b, int c, int d, float shade)
        {
            foreach (int index in new[] { a, b, c, a, c, d })
            {
                Vector3 p = corners[index];
                values.AddRange([p.X, p.Y, p.Z, shade]);
            }
        }
        Face(0, 1, 2, 3, .7f); Face(4, 5, 6, 7, .85f);
        Face(0, 3, 7, 4, .65f); Face(1, 2, 6, 5, .8f);
        Face(0, 1, 5, 4, .55f); Face(3, 2, 6, 7, 1);
        return values.ToArray();
    }

    public void Begin(int width, int height, Matrix4x4 camera, Matrix4x4 lens)
    {
        GL.Viewport(0, 0, width, height);
        GL.ClearColor(.055f, .077f, .11f, 1);
        GL.Enable(EnableCap.DepthTest);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        GL.BindVertexArray(cube);
        Matrix(view, camera);
        Matrix(projection, lens);
    }

    public void DrawBox(Vector3 center, Vector3 size, Vector3 color) =>
        DrawBox(Transforms.Model(center, size), color);

    public void DrawBox(Matrix4x4 transform, Vector3 color)
    {
        Matrix(model, transform);
        GL.Uniform3(tint, color.X, color.Y, color.Z);
        GL.DrawArrays(PrimitiveType.Triangles, 0, 36);
    }

    public void DrawWorld(Scenario scenario, Snapshot state)
    {
        Box room = scenario.World;
        float loadBottom = Box.Around(state.Position, scenario.HalfSize).Min.Y;
        float stripeHeight = MathF.Min(.01f, MathF.Min(room.Size.Y / 20, (loadBottom - room.Min.Y) / 2));
        float stripeWidth = MathF.Min(.015f, room.Size.X / 100);
        DrawBox(new(room.Center.X, room.Min.Y - .10f, room.Center.Z), new(room.Size.X, .2f, room.Size.Z), new(.25f, .31f, .38f));
        if (stripeHeight > 0)
        {
            for (int n = -6; n <= 6; n++)
            {
                DrawBox(new(room.Center.X + n * room.Size.X / 14, room.Min.Y + stripeHeight / 2, room.Center.Z),
                    new(stripeWidth, stripeHeight, room.Size.Z), new(.34f,.42f,.49f));
            }
        }

        if (GoalMarker.Pad(scenario) is Box goalPad)
            DrawBox(goalPad.Center, goalPad.Size, new(.22f, .85f, .66f));
        foreach (Box post in GoalMarker.Posts(scenario))
            DrawBox(post.Center, post.Size, new(.45f, 1, .81f));

        foreach (Barrier barrier in scenario.Barriers)
        {
            Box b = barrier.Bounds;
            DrawBox(b.Center, b.Size, barrier.Forbidden ? new(.74f, .19f, .28f) : new(.7f, .46f, .23f));
            if (barrier.Forbidden)
                for (int i = 1; i < 6; i++)
                    DrawBox(new(b.Min.X + b.Size.X * i / 6, b.Max.Y + .015f, b.Center.Z),
                        new(b.Size.X / 16, .03f, b.Size.Z), new(1, .79f, .3f));
        }

        float beam = room.Max.Y + .35f;
        DrawBox(new(room.Center.X, beam + .24f, state.Position.Z), new(room.Size.X, .15f, .23f), new(.41f, .56f, .71f));
        Matrix4x4 hoist = Transforms.Hoist(state.Position, beam);
        DrawBox(Transforms.Model(Vector3.Zero, new(.65f,.28f,.58f)) * hoist, new(.54f,.68f,.84f));
        float cableLength = beam - state.Position.Y - scenario.HalfSize.Y;
        DrawBox(Transforms.Model(new(0, -cableLength / 2, 0), new(.04f, cableLength, .04f)) * hoist, new(.8f,.86f,.9f));
        DrawBox(state.Position, scenario.HalfSize * 2, new(.25f,.67f,1));
    }

    public void Hud(float[] vertices)
    {
        GL.Disable(EnableCap.DepthTest);
        Matrix(model, Matrix4x4.Identity);
        Matrix(view, Matrix4x4.Identity);
        Matrix(projection, Matrix4x4.Identity);
        GL.BindVertexArray(overlay);
        GL.BindBuffer(BufferTarget.ArrayBuffer, overlayBuffer);
        GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * sizeof(float), vertices, BufferUsageHint.StreamDraw);
        GL.Uniform3(tint, .91f, .96f, 1);
        GL.DrawArrays(PrimitiveType.Triangles, 0, vertices.Length / 4);
    }

    private static void Matrix(int location, Matrix4x4 matrix) =>
        GL.UniformMatrix4(location, 1, false, Transforms.Upload(matrix));

    public static void Check(string action)
    {
        ErrorCode error = GL.GetError();
        if (error != ErrorCode.NoError) throw new InvalidOperationException($"{action}: {error}");
    }

    public void Dispose()
    {
        GL.DeleteBuffer(cubeBuffer);
        GL.DeleteBuffer(overlayBuffer);
        GL.DeleteVertexArray(cube);
        GL.DeleteVertexArray(overlay);
        GL.DeleteProgram(program);
        Check("resource disposal");
    }
}
