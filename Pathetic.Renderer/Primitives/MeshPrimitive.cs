namespace Pathetic.Renderer.Primitives;

public readonly record struct MeshPrimitive(MeshAsset Asset) : IPrimitive
{
    public AxisAlignedBoundingBox GetBounds(in PrimitiveTransform transform) =>
        Asset.GetBounds(transform);

    public AxisAlignedBoundingBox GetTriangleBounds(int index, in PrimitiveTransform transform) =>
        Asset.GetTriangleBounds(index, transform);
}
