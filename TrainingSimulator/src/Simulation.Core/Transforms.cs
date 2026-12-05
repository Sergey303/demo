using System.Numerics;

namespace Simulation.Core;

public static class Transforms
{
    public static Matrix4x4 Model(Vector3 center, Vector3 size) =>
        Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center);

    public static Matrix4x4 RoomPerspective(float aspect, float span, float distance) =>
        Perspective(aspect, MathF.Min(.05f, .05f * span), distance + 4 * span);

    public static Matrix4x4 Perspective(float aspect, float near, float far)
    {
        if (!float.IsFinite(aspect) || aspect <= 0 || !float.IsFinite(near) || !float.IsFinite(far) || near <= 0 || far <= near)
            throw new ArgumentOutOfRangeException(nameof(aspect));
        float f = 1 / MathF.Tan(MathF.PI / 6);
        return new(f / aspect, 0, 0, 0, 0, f, 0, 0, 0, 0,
            (far + near) / (near - far), -1, 0, 0, 2 * far * near / (near - far), 0);
    }

    // The row-major bytes of the CPU row-vector matrix are the column-major
    // bytes of its transpose, which GLSL multiplies by a column vector.
    public static float[] Upload(Matrix4x4 m) =>
        [m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24,
         m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44];

    public static Matrix4x4 Hoist(Vector3 load, float beamHeight) =>
        Matrix4x4.CreateTranslation(load.X, beamHeight, load.Z);
}
