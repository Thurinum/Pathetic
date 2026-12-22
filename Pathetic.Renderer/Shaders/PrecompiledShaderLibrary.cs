using NeoVeldrid;
using Pathetic.Renderer.Utils;

namespace Pathetic.Renderer.Shaders;

public readonly record struct ShaderBinding(string Name, ResourceKind Kind, uint Slot, uint Space);
public readonly record struct CompiledShader(
    byte[] Spirv,
    UIntVector3 GroupSize,
    IReadOnlyList<ShaderBinding> Bindings);

public sealed class PrecompiledShaderLibrary
{
    public const string EntryPointName = "main";

    private readonly ShaderModuleCatalog _catalog = new();

    public CompiledShader LoadComputeShader(string moduleName)
    {
        ShaderModuleRegistration registration = _catalog.Get(moduleName);
        ShaderModule module = registration.Module;

        List<ShaderBinding> bindings = [];

        foreach (ShaderParameter parameter in module.Parameters)
        {
            bindings.Add(new ShaderBinding(
                parameter.Name,
                MapKind(parameter.Kind, moduleName),
                parameter.Slot,
                parameter.Space));
        }

        bindings.Sort(static (a, b) => a.Space != b.Space
            ? a.Space.CompareTo(b.Space)
            : a.Slot.CompareTo(b.Slot));

        return new CompiledShader(
            LoadSpirv(registration),
            new UIntVector3(module.GroupSizeX, module.GroupSizeY, module.GroupSizeZ),
            bindings);
    }

    private static byte[] LoadSpirv(ShaderModuleRegistration registration)
    {
        ShaderModule module = registration.Module;
        using Stream stream = registration.Assembly.GetManifestResourceStream(module.SpirvResourceName)
            ?? throw new InvalidOperationException($"Shader module '{module.Name}' is missing its embedded SPIR-V resource '{module.SpirvResourceName}'.");

        using MemoryStream buffer = new();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static ResourceKind MapKind(ShaderResourceKind kind, string moduleName) => kind switch
    {
        ShaderResourceKind.Texture => ResourceKind.TextureReadOnly,
        ShaderResourceKind.MutableTexture => ResourceKind.TextureReadWrite,
        ShaderResourceKind.Sampler => ResourceKind.Sampler,
        ShaderResourceKind.UniformBuffer => ResourceKind.UniformBuffer,
        ShaderResourceKind.Buffer => ResourceKind.StructuredBufferReadOnly,
        ShaderResourceKind.MutableBuffer => ResourceKind.StructuredBufferReadWrite,
        _ => throw new InvalidOperationException($"Shader module '{moduleName}' uses unsupported binding kind '{kind}'."),
    };
}
