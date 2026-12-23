namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Translates a renderer-neutral primitive into a renderer-specific representation.
/// </summary>
public interface IPrimitiveAdapter
{
    Type PrimitiveType { get; }

    void Add(PrimitiveInstance instance);

    void Update(PrimitiveInstance instance);

    void Remove(PrimitiveInstanceId id);
}
