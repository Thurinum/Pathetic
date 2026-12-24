using System.Numerics;

namespace Pathetic.Renderer.Shaders.Gpu;

public partial record struct Sphere : Primitives.IPrimitive
{
    public Primitives.AxisAlignedBoundingBox GetBounds(in Primitives.PrimitiveTransform transform)
    {
        Vector3 radius = new(Radius);
        return new Primitives.AxisAlignedBoundingBox(transform.Position - radius, transform.Position + radius);
    }
}
