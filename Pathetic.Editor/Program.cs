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
    return;
}

appPath = Path.GetFullPath(appPath);
editorsPath = Path.GetFullPath(editorsPath ?? appPath);

Assembly appAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(appPath, "DemoApp.dll"));
IGameModule module = appAssembly.GetTypes()
    .Where(type => typeof(IGameModule).IsAssignableFrom(type) && type is { IsAbstract: false, IsInterface: false })
    .Select(type => (IGameModule)Activator.CreateInstance(type)!)
    .First();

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
if (File.Exists(editorAssemblyPath))
{
    Assembly editorAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(editorAssemblyPath);
    editorAssemblies.Add(editorAssembly);

    foreach (Type type in editorAssembly.GetTypes().Where(type => typeof(IEditorModule).IsAssignableFrom(type) && type is { IsAbstract: false, IsInterface: false }))
        ((IEditorModule)Activator.CreateInstance(type)!).ConfigureServices(builder.Services);
}

using var host = builder.Build();

EditorHost editor = host.Services.GetRequiredService<EditorHost>();
foreach (Assembly editorAssembly in editorAssemblies)
    editor.Register(editorAssembly);

await host.StartAsync();
module.Run(host.Services, editor.Draw);
await host.StopAsync();
return;
