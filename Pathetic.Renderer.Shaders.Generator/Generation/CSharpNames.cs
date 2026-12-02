using Microsoft.CodeAnalysis.CSharp;

namespace Pathetic.Renderer.Shaders.Generator.Generation;

internal static class CSharpNames
{
    public const string GpuNamespace = "Pathetic.Renderer.Shaders.Gpu";

    public static string Escape(string name)
    {
        bool isLanguageKeyword = SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None;
        bool isContextualKeyword = SyntaxFacts.GetContextualKeywordKind(name) != SyntaxKind.None;
        return isLanguageKeyword || isContextualKeyword ? "@" + name : name;
    }
}
