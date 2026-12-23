namespace Pathetic.Renderer.Shaders.Gpu;

public partial record struct Plane : Primitives.IPrimitive
{
    public Primitives.AxisAlignedBoundingBox GetBounds(in Primitives.PrimitiveTransform transform) =>
        Primitives.AxisAlignedBoundingBox.Empty
            .Include(Center - U - V)
            .Include(Center + U - V)
            .Include(Center - U + V)
            .Include(Center + U + V);
}
