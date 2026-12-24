using System.Reflection;

namespace Pathetic.Renderer.Primitives;

public sealed record PrimitiveBinding(Type PrimitiveType, string BufferName);

/// <summary>
/// Renderer opt-in metadata. Shader modules declare their supported primitives by binding a
/// shared primitive type in a structured buffer; the generator emits this information.
/// </summary>
public sealed class RendererPrimitiveBindings(string rendererName, Assembly rendererAssembly)
{
    private readonly List<PrimitiveBinding> _bindings = [];

    public string RendererName { get; } = rendererName;
    public Assembly RendererAssembly { get; } = rendererAssembly;
    internal IReadOnlyList<PrimitiveBinding> Bindings => _bindings;

    public void Add(Type primitiveType, string bufferName) =>
        _bindings.Add(new PrimitiveBinding(primitiveType, bufferName));
}
