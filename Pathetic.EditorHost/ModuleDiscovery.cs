using System.Reflection;
using Pathetic.AppHost;
using Pathetic.Editor;

namespace Pathetic.EditorHost;

public static class ModuleDiscovery
{
    public static IGameModule FindGameModule(Assembly appAssembly)
    {
        IGameModule? module = appAssembly.GetTypes()
            .Where(type => typeof(IGameModule).IsAssignableFrom(type) && type is { IsAbstract: false, IsInterface: false })
            .Select(type => (IGameModule)Activator.CreateInstance(type)!)
            .FirstOrDefault();

        return module ?? throw new EditorHostException($"Assembly '{appAssembly.GetName().Name}' contains no {nameof(IGameModule)} implementation.");
    }

    public static IReadOnlyList<Assembly> LoadEditorAssemblies(string editorsPath, string appAssemblyName, AssemblyResolver resolver)
    {
        string editorAssemblyPath = Path.Combine(editorsPath, $"{appAssemblyName}.Editor.dll");
        if (!File.Exists(editorAssemblyPath))
            throw new EditorHostException($"Editor assembly not found: '{editorAssemblyPath}'. Pass --editors <directory> containing '{appAssemblyName}.Editor.dll'.");

        return [.. Directory.GetFiles(editorsPath, "*.Editor.dll", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(path => resolver.LoadEditorAssembly(path, editorsPath))];
    }

    public static IReadOnlyList<IEditorModule> FindEditorModules(IEnumerable<Assembly> assemblies)
    {
        return [.. assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => typeof(IEditorModule).IsAssignableFrom(type) && type is { IsAbstract: false, IsInterface: false })
            .Select(type => (IEditorModule)Activator.CreateInstance(type)!)];
    }
}
