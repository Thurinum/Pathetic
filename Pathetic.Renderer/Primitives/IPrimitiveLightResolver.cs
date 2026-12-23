namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Reports the renderer's GPU light references for a primitive instance.
/// </summary>
public interface IPrimitiveLightResolver
{
    void CollectLightRefs(PrimitiveInstanceId id, List<Gpu.BvhPrimitiveRef> lights);
}
