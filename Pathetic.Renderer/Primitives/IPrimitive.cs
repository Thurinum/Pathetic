namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Scene primitive contract. The authoritative data layout comes from Slang-generated partial
/// structs; this interface only adds renderer-neutral behavior such as bounds.
/// </summary>
public interface IPrimitive
{
    AxisAlignedBoundingBox GetBounds(in PrimitiveTransform transform);
}
