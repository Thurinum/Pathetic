namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Maps between the renderer's GPU primitive indices and neutral scene primitive instances.
/// </summary>
public interface IPrimitiveHitResolver
{
    Gpu.PrimitiveType HitType { get; }

    bool TryResolveHit(uint index, out PrimitiveInstanceId id, out int part);

    bool TryGetSelectionRef(PrimitiveInstanceId id, int part, out uint index);
}
