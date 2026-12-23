namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Associates a hand-written primitive baker with the shared primitive type it translates.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PrimitiveBakerAttribute(Type primitiveType) : Attribute
{
    public Type PrimitiveType { get; } = primitiveType;
}
