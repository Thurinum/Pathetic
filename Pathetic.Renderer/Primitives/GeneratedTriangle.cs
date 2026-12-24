using System.Numerics;

namespace Pathetic.Renderer.Shaders.Gpu;

public partial record struct Triangle : Primitives.IPrimitive
{
    public Primitives.AxisAlignedBoundingBox GetBounds(in Primitives.PrimitiveTransform transform)
    {
        Matrix4x4 matrix = transform.ToMatrix();
        Vector3 v0 = Vector3.Transform(V0, matrix);
        Vector3 v1 = Vector3.Transform(V1, matrix);
        Vector3 v2 = Vector3.Transform(V2, matrix);
        return Primitives.AxisAlignedBoundingBox.Empty.Include(v0).Include(v1).Include(v2);
    }
}
