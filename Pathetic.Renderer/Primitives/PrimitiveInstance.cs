using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Renderer.Primitives;

public readonly record struct PrimitiveInstanceId(ulong Value)
{
    public static readonly PrimitiveInstanceId Invalid = new(0);
    public bool IsValid => Value != 0;
}

public readonly record struct PrimitiveInstance(
    PrimitiveInstanceId Id,
    SceneObject Owner,
    IPrimitive Primitive,
    Gpu.Material Material,
    PrimitiveTransform Transform);
