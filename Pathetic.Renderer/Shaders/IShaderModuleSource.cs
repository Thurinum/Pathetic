namespace Pathetic.Renderer.Shaders;

public interface IShaderModuleSource
{
    IReadOnlyList<ShaderModule> GetModules();
}
