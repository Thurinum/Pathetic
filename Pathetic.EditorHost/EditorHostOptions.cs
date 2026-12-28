namespace Pathetic.EditorHost;

public sealed record EditorHostOptions(
    string AppPath,
    string EditorsPath,
    string AppAssemblyPath,
    string[] Args)
{
    public const string Usage = "Usage: Pathetic.EditorHost --app <game-output-directory> [--editors <editor-assemblies-directory>] [--assembly <name-or-path>]";

    public static EditorHostOptions Parse(string[] args)
    {
        string? appPath = null;
        string? editorsPath = null;
        string? appAssemblyOption = null;

        for (int i = 0; i < args.Length - 1; i++)
        {
            switch (args[i])
            {
                case "--app":
                    appPath = args[i + 1];
                    i++;
                    break;
                case "--editors":
                    editorsPath = args[i + 1];
                    i++;
                    break;
                case "--assembly":
                    appAssemblyOption = args[i + 1];
                    i++;
                    break;
            }
        }

        if (appPath is null)
            throw new EditorHostException(Usage);

        appPath = Path.GetFullPath(appPath);
        editorsPath = Path.GetFullPath(editorsPath ?? appPath);

        if (!Directory.Exists(appPath))
            throw new EditorHostException($"Game output directory not found: '{appPath}'.");

        string appAssemblyPath = ResolveAppAssembly(appPath, appAssemblyOption);
        return new EditorHostOptions(appPath, editorsPath, appAssemblyPath, args);
    }

    private static string ResolveAppAssembly(string appPath, string? assemblyOption)
    {
        if (assemblyOption is not null)
        {
            string candidate = Path.IsPathRooted(assemblyOption)
                ? assemblyOption
                : Path.Combine(appPath, assemblyOption);

            if (!candidate.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                candidate += ".dll";

            if (!File.Exists(candidate))
                throw new EditorHostException($"Application assembly not found: '{Path.GetFullPath(candidate)}'.");

            return Path.GetFullPath(candidate);
        }

        string[] candidates = [.. Directory.GetFiles(appPath, "*.runtimeconfig.json")
            .OrderBy(static path => path, StringComparer.Ordinal)
            .Select(path => Path.Combine(appPath, Path.GetFileName(path)[..^".runtimeconfig.json".Length] + ".dll"))
            .Where(File.Exists)];

        return candidates.Length switch
        {
            0 => throw new EditorHostException($"Could not find an application assembly in '{appPath}'."),
            > 1 => throw new EditorHostException($"Multiple application assemblies found in '{appPath}': {string.Join(", ", candidates.Select(Path.GetFileName))}. Pass --assembly <name-or-path> to choose one."),
            _ => candidates[0],
        };
    }
}
