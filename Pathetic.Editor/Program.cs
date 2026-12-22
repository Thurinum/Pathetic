using System.Reflection;
using System.Runtime.Loader;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pathetic.Editor;
using Pathetic.Editor.DI;
using Pathetic.Renderer;
using Pathetic.SceneGraph;

string? appPath = null;
string? editorsPath = null;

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
    }
}

if (appPath is null)
{
    Console.Error.WriteLine("Usage: Pathetic.Editor --app <game-output-directory> [--editors <editor-assemblies-directory>]");
    return 1;
}

appPath = Path.GetFullPath(appPath);
editorsPath = Path.GetFullPath(editorsPath ?? appPath);

if (!Directory.Exists(appPath))
{
    Console.Error.WriteLine($"Game output directory not found: '{appPath}'.");
    return 1;
}

string? appAssemblyPath = Directory.GetFiles(appPath, "*.runtimeconfig.json")
    .Select(path => Path.Combine(appPath, Path.GetFileName(path)[..^".runtimeconfig.json".Length] + ".dll"))
    .FirstOrDefault(File.Exists);

if (appAssemblyPath is null)
{
    Console.Error.WriteLine($"Could not find an application assembly in '{appPath}'.");
    return 1;
}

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
builder.Configuration.AddIniFile(iniPath, optional: false, reloadOnChange: false);
builder.Configuration.AddCommandLine(args);

builder.Services.AddSingleton(new ContentRoot(appPath));
module.ConfigureServices(builder.Services);
builder.Services.AddEditor();

List<Assembly> editorAssemblies = [];

string editorAssemblyPath = Path.Combine(editorsPath, $"{appAssembly.GetName().Name}.Editor.dll");
if (!File.Exists(editorAssemblyPath))
{
    Console.Error.WriteLine($"Editor assembly not found: '{editorAssemblyPath}'. Pass --editors <directory> containing '{appAssembly.GetName().Name}.Editor.dll'.");
    return 1;
}

Assembly editorAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(editorAssemblyPath);
editorAssemblies.Add(editorAssembly);

int editorModuleCount = 0;

foreach (Type type in editorAssembly.GetTypes().Where(type => typeof(IEditorModule).IsAssignableFrom(type) && type is { IsAbstract: false, IsInterface: false }))
{
    ((IEditorModule)Activator.CreateInstance(type)!).ConfigureServices(builder.Services);
    editorModuleCount++;
}

if (editorModuleCount == 0)
{
    Console.Error.WriteLine($"Editor assembly '{editorAssemblyPath}' contains no {nameof(IEditorModule)} implementation.");
    return 1;
}

using var host = builder.Build();

EditorHost editor = host.Services.GetRequiredService<EditorHost>();
foreach (Assembly assembly in editorAssemblies)
    editor.Register(assembly);

await host.StartAsync();
module.Run(host.Services, editor.Draw);
await host.StopAsync();
return 0;