using Pathetic.Renderer.Primitives;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Renderer.Raycast;

public readonly record struct RaycastHit(
    float Distance,
    PrimitiveInstanceId Primitive,
    int Part,
    SceneObject? Owner)
{
    public static RaycastHit Miss => new(-1, PrimitiveInstanceId.Invalid, 0, null);

    public bool IsHit => Primitive.IsValid;
}

public readonly record struct RaycastResponse(RaycastRequest Request, RaycastHit Hit);
