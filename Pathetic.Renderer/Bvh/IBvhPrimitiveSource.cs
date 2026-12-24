namespace Pathetic.Renderer.Bvh;

public interface IBvhPrimitiveSource
{
    uint Revision { get; }

    void CollectPrimitives(List<BvhPrimitiveRef> output);
}
