using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pathetic.Editor;
using Pathetic.Editor.DI;
using Pathetic.Editor.ImGui;
using Pathetic.Editor.ImGui.DI;
using Pathetic.Renderer;
using Pathetic.AppHost;

string? appPath = null;
string? editorsPath = null;
string? appAssemblyOption = null;
List<(string Directory, AssemblyDependencyResolver Resolver)> resolvers = [];

Assembly? ResolveAssembly(AssemblyLoadContext context, AssemblyName name)
{
    foreach ((string directory, AssemblyDependencyResolver resolver) in resolvers)
    {
        string? path = resolver.ResolveAssemblyToPath(name);

        if (path is null && name.Name is not null)
        {
            string candidate = Path.Combine(directory, name.Name + ".dll");
            if (File.Exists(candidate))
                path = candidate;
        }

        if (path is not null)
            return context.LoadFromAssemblyPath(path);
    }

    return null;
}

IntPtr ResolveUnmanagedDll(Assembly assembly, string name)
{
    foreach ((_, AssemblyDependencyResolver resolver) in resolvers)
    {
        string? path = resolver.ResolveUnmanagedDllToPath(name);
        if (path is not null)
            return NativeLibrary.Load(path);
    }

    return IntPtr.Zero;
}

AssemblyLoadContext.Default.Resolving += ResolveAssembly;
AssemblyLoadContext.Default.ResolvingUnmanagedDll += ResolveUnmanagedDll;

for (int i = 0; i < args.Length - 1; i++)
{
    switch (args[i])
    {
        case "--app":
            appPath = args[i + 1];
            break;
        case "--editors":
            editorsPath = args[i + 1];
            break;
        case "--assembly":
            appAssemblyOption = args[i + 1];
            break;
    }
}

if (appPath is null)
{
    Console.Error.WriteLine("Usage: Pathetic.Editor --app <game-output-directory> [--editors <editor-assemblies-directory>] [--assembly <name-or-path>]");
    return 1;
}

appPath = Path.GetFullPath(appPath);
editorsPath = Path.GetFullPath(editorsPath ?? appPath);

if (!Directory.Exists(appPath))
{
    Console.Error.WriteLine($"Game output directory not found: '{appPath}'.");
    return 1;
}

string? appAssemblyPath;

if (appAssemblyOption is not null)
{
    string candidate = Path.IsPathRooted(appAssemblyOption)
        ? appAssemblyOption
        : Path.Combine(appPath, appAssemblyOption);

    if (!candidate.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        candidate += ".dll";

    if (!File.Exists(candidate))
    {
        Console.Error.WriteLine($"Application assembly not found: '{Path.GetFullPath(candidate)}'.");
        return 1;
    }

    appAssemblyPath = Path.GetFullPath(candidate);
}
else
{
    string[] candidates = [.. Directory.GetFiles(appPath, "*.runtimeconfig.json")
        .OrderBy(static path => path, StringComparer.Ordinal)
        .Select(path => Path.Combine(appPath, Path.GetFileName(path)[..^".runtimeconfig.json".Length] + ".dll"))
        .Where(File.Exists)];

    if (candidates.Length == 0)
    {
        Console.Error.WriteLine($"Could not find an application assembly in '{appPath}'.");
        return 1;
    }

    if (candidates.Length > 1)
    {
        Console.Error.WriteLine($"Multiple application assemblies found in '{appPath}': {string.Join(", ", candidates.Select(Path.GetFileName))}. Pass --assembly <name-or-path> to choose one.");
        return 1;
    }

    appAssemblyPath = candidates[0];
}

resolvers.Add((Path.GetDirectoryName(appAssemblyPath) ?? appPath, new AssemblyDependencyResolver(appAssemblyPath)));
Assembly appAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(appAssemblyPath);
IGameModule? module = appAssembly.GetTypes()
    .Where(type => typeof(IGameModule).IsAssignableFrom(type) && type is { IsAbstract: false, IsInterface: false })
    .Select(type => (IGameModule)Activator.CreateInstance(type)!)
    .FirstOrDefault();

if (module is null)
{
    Console.Error.WriteLine($"Assembly '{appAssembly.GetName().Name}' contains no {nameof(IGameModule)} implementation.");
    return 1;
}

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

string iniPath = Path.Combine(appPath, "Pathetic.ini");
string localIniPath = Path.Combine(appPath, "Pathetic.local.ini");
builder.Configuration.AddIniFile(iniPath, optional: false, reloadOnChange: false);
builder.Configuration.AddIniFile(localIniPath, optional: true, reloadOnChange: false);
builder.Configuration.AddCommandLine(args);

builder.Services.AddSingleton(new ContentRoot(appPath));
module.ConfigureServices(builder.Services);
builder.Services.AddEditor();
builder.Services.AddEditorImGui();

List<Assembly> editorAssemblies = [];

string editorAssemblyPath = Path.Combine(editorsPath, $"{appAssembly.GetName().Name}.Editor.dll");
if (!File.Exists(editorAssemblyPath))
{
    Console.Error.WriteLine($"Editor assembly not found: '{editorAssemblyPath}'. Pass --editors <directory> containing '{appAssembly.GetName().Name}.Editor.dll'.");
    return 1;
}

int editorModuleCount = 0;

foreach (string path in Directory.GetFiles(editorsPath, "*.Editor.dll", SearchOption.TopDirectoryOnly).Order(StringComparer.OrdinalIgnoreCase))
{
    resolvers.Add((Path.GetDirectoryName(path) ?? editorsPath, new AssemblyDependencyResolver(path)));
    AssemblyName candidateName = AssemblyName.GetAssemblyName(path);
    Assembly? assembly = AppDomain.CurrentDomain.GetAssemblies()
        .FirstOrDefault(loaded => string.Equals(loaded.GetName().Name, candidateName.Name, StringComparison.OrdinalIgnoreCase));
    assembly ??= AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
    editorAssemblies.Add(assembly);

    foreach (Type type in assembly.GetTypes().Where(type => typeof(IEditorModule).IsAssignableFrom(type) && type is { IsAbstract: false, IsInterface: false }))
    {
        ((IEditorModule)Activator.CreateInstance(type)!).ConfigureServices(builder.Services);
        editorModuleCount++;
    }
}

if (editorModuleCount == 0)
{
    Console.Error.WriteLine($"No {nameof(IEditorModule)} implementations found in '{editorsPath}'.");
    return 1;
}

using var host = builder.Build();

ImGuiEditorHost editor = host.Services.GetRequiredService<ImGuiEditorHost>();
editor.Register(typeof(Editor).Assembly);
foreach (Assembly assembly in editorAssemblies)
    editor.Register(assembly);

await host.StartAsync();
module.Run(host.Services, editor.Draw);
await host.StopAsync();
return 0;