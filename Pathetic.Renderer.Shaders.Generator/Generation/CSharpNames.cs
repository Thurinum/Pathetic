using Microsoft.CodeAnalysis.CSharp;

namespace Pathetic.Renderer.Shaders.Generator.Generation;

internal static class CSharpNames
{
    public const string GpuNamespace = "Pathetic.Renderer.Shaders.Gpu";

    public static string Escape(string name) => IsLanguageKeyword(name) ? "@" + name : name;
    private static bool IsLanguageKeyword(string str) => SyntaxFacts.GetKeywordKind(str) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(str) != SyntaxKind.None;

    public static string RegistryClassName(string assemblyName)
    {
        char[] characters = assemblyName.Select(static character => char.IsLetterOrDigit(character) || character == '_' ? character : '_').ToArray();
        string name = new(characters);

        if (name.Length == 0 || char.IsDigit(name[0]))
            name = "_" + name;

        return name + "ShaderModuleRegistry";
    }
}
