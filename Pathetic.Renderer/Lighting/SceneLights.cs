using Pathetic.Renderer.Primitives;

namespace Pathetic.Renderer.Lighting;

public readonly record struct LightList(uint Version, Gpu.BvhPrimitiveRef[] Items);

public sealed class SceneLights(PrimitiveSync primitives)
{
    public LightList GetLights() => primitives.GetLights();
}
