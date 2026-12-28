using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pathetic.AppHost;
using Pathetic.Editor;
using Pathetic.Editor.DI;
using Pathetic.Editor.ImGui;
using Pathetic.Editor.ImGui.DI;
using Pathetic.Renderer;

namespace Pathetic.EditorHost;

public static class EditorHostRunner
{
    public static async Task<int> RunAsync(EditorHostOptions options)
    {
        using AssemblyResolver resolver = new();

        Assembly appAssembly = resolver.LoadAppAssembly(options.AppAssemblyPath, options.AppPath);
        IGameModule gameModule = ModuleDiscovery.FindGameModule(appAssembly);

        string appAssemblyName = appAssembly.GetName().Name
            ?? throw new EditorHostException($"Application assembly '{options.AppAssemblyPath}' has no name.");
        IReadOnlyList<Assembly> editorAssemblies = ModuleDiscovery.LoadEditorAssemblies(options.EditorsPath, appAssemblyName, resolver);
        IReadOnlyList<IEditorModule> editorModules = ModuleDiscovery.FindEditorModules(editorAssemblies);

        if (editorModules.Count == 0)
            throw new EditorHostException($"No {nameof(IEditorModule)} implementations found in '{options.EditorsPath}'.");

        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = options.Args,
            ContentRootPath = AppContext.BaseDirectory
        });

        string iniPath = Path.Combine(options.AppPath, "Pathetic.ini");
        string localIniPath = Path.Combine(options.AppPath, "Pathetic.local.ini");
        builder.Configuration.AddIniFile(iniPath, optional: false, reloadOnChange: false);
        builder.Configuration.AddIniFile(localIniPath, optional: true, reloadOnChange: false);
        builder.Configuration.AddCommandLine(options.Args);

        builder.Services.AddSingleton(new ContentRoot(options.AppPath));
        gameModule.ConfigureServices(builder.Services);
        builder.Services.AddEditor();
        builder.Services.AddEditorImGui();

        foreach (IEditorModule editorModule in editorModules)
            editorModule.ConfigureServices(builder.Services);

        using IHost host = builder.Build();

        ImGuiEditorHost editor = host.Services.GetRequiredService<ImGuiEditorHost>();
        editor.Register(typeof(Pathetic.Editor.Editor).Assembly);
        foreach (Assembly assembly in editorAssemblies)
            editor.Register(assembly);

        await host.StartAsync();
        gameModule.Run(host.Services, editor.Draw);
        await host.StopAsync();
        return 0;
    }
}
