namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Hand-written adapter from a semantic scene primitive to its renderer runtime representation.
/// </summary>
public interface IPrimitiveBaker
{
    Type PrimitiveType { get; }

    void Add(PrimitiveInstance instance);

    void Update(PrimitiveInstance instance, PrimitiveChange changes);

    void UpdateTransform(PrimitiveInstance instance);

    void Remove(PrimitiveInstanceId id);
}
