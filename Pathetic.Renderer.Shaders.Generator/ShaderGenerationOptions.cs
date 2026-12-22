namespace Pathetic.Renderer.Shaders.Generator;

internal sealed record ShaderGenerationOptions(
    IReadOnlyList<string> ShaderDirectories,
    IReadOnlyList<string> IncludeDirectories,
    string AssemblyName,
    string OutputDirectory,
    bool ProfileCounters);
