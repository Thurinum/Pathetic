using System.Numerics;

namespace Pathetic.Renderer.Primitives;

public sealed record MeshAsset(Gpu.Triangle[] Triangles, Gpu.Material Material)
{
    public AxisAlignedBoundingBox GetBounds(in PrimitiveTransform transform)
    {
        Matrix4x4 matrix = transform.ToMatrix();
        AxisAlignedBoundingBox bounds = AxisAlignedBoundingBox.Empty;

        foreach (Gpu.Triangle triangle in Triangles)
        {
            bounds = bounds
                .Include(Vector3.Transform(triangle.V0, matrix))
                .Include(Vector3.Transform(triangle.V1, matrix))
                .Include(Vector3.Transform(triangle.V2, matrix));
        }

        return bounds;
    }

    public AxisAlignedBoundingBox GetTriangleBounds(int index, in PrimitiveTransform transform)
    {
        Gpu.Triangle triangle = Triangles[index];
        Matrix4x4 matrix = transform.ToMatrix();
        Vector3 v0 = Vector3.Transform(triangle.V0, matrix);
        Vector3 v1 = Vector3.Transform(triangle.V1, matrix);
        Vector3 v2 = Vector3.Transform(triangle.V2, matrix);
        return AxisAlignedBoundingBox.Empty.Include(v0).Include(v1).Include(v2);
    }
}
