namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Associates a hand-written primitive adapter with the shared primitive type it translates.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PrimitiveAdapterAttribute(Type primitiveType) : Attribute
{
    public Type PrimitiveType { get; } = primitiveType;
}
