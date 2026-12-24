namespace Pathetic.Renderer.Shaders;

/// <summary>
/// Declares that a shader module uses a shared primitive type through a structured buffer binding.
/// Emitted automatically by the shader generator for discovered primitive bindings.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class ShaderPrimitiveBindingAttribute(Type primitiveType, string bufferName) : Attribute
{
    public Type PrimitiveType { get; } = primitiveType;
    public string BufferName { get; } = bufferName;
}
