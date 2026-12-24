using System.Numerics;

namespace Pathetic.Renderer.Primitives;

public readonly record struct PrimitiveTransform(Vector3 Position, Quaternion Rotation, Vector3 Scale)
{
    public static PrimitiveTransform Identity => new(Vector3.Zero, Quaternion.Identity, Vector3.One);

    public Matrix4x4 ToMatrix() =>
        Matrix4x4.CreateScale(Scale)
        * Matrix4x4.CreateFromQuaternion(Rotation)
        * Matrix4x4.CreateTranslation(Position);
}
