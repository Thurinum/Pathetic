namespace Pathetic.Renderer.Shaders.Generator.Generation;

internal static class CSharpNames
{
        public const string GpuNamespace = "Pathetic.Renderer.Shaders.Gpu";

    private static readonly HashSet<string> Keywords =
    [
        "abstract", "add", "alias", "and", "args", "as", "ascending", "async", "await",
        "base", "bool", "break", "by", "byte", "case", "catch", "char", "checked", "class",
        "const", "continue", "decimal", "default", "delegate", "descending", "do", "double",
        "dynamic", "else", "enum", "equals", "event", "explicit", "extern", "extension", "false",
        "field", "file", "finally", "fixed", "float", "for", "foreach", "from", "get", "global",
        "goto", "group", "if", "implicit", "in", "init", "int", "interface", "internal", "into",
        "is", "join", "let", "lock", "long", "managed", "nameof", "namespace", "new", "nint",
        "not", "notnull", "null", "nuint", "object", "on", "operator", "or", "orderby", "out",
        "override", "params", "partial", "private", "protected", "public", "readonly", "record",
        "ref", "remove", "required", "return", "sbyte", "scoped", "sealed", "select", "set",
        "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw",
        "true", "try", "typeof", "uint", "ulong", "unchecked", "unmanaged", "unsafe", "ushort",
        "using", "value", "var", "virtual", "void", "volatile", "when", "where", "while", "with",
        "yield",
    ];

    public static string Escape(string name) =>
        Keywords.Contains(name) ? "@" + name : name;

    public static string RegistryClassName(string assemblyName)
    {
        char[] characters = assemblyName.Select(static character =>
            char.IsLetterOrDigit(character) || character == '_' ? character : '_').ToArray();
        string name = new string(characters);

        if (name.Length == 0 || char.IsDigit(name[0]))
            name = "_" + name;

        return name + "ShaderModuleRegistry";
    }
}
