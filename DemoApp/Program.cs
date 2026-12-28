using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using DemoApp;
using Pathetic.Renderer;
#if EDITOR
using Pathetic.App.Editor;
using Pathetic.Editor.DI;
using Pathetic.Editor.ImGui;
using Pathetic.Editor.ImGui.DI;
using Pathetic.Renderer.PathTracer.Editor.DI;
#endif

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

string iniPath = Path.Combine(AppContext.BaseDirectory, "Pathetic.ini");
string localIniPath = Path.Combine(AppContext.BaseDirectory, "Pathetic.local.ini");
builder.Configuration.AddIniFile(iniPath, optional: false, reloadOnChange: false);
builder.Configuration.AddIniFile(localIniPath, optional: true, reloadOnChange: false);
builder.Configuration.AddCommandLine(args);

builder.Services.AddSingleton(new ContentRoot(AppContext.BaseDirectory));

AppModule module = new();
module.ConfigureServices(builder.Services);

#if EDITOR
builder.Services.AddEditor();
builder.Services.AddEditorImGui();
builder.Services.AddAppEditor();
builder.Services.AddPathTracerEditor();
#endif

using var host = builder.Build();

await host.StartAsync();
#if EDITOR
module.Run(host.Services, host.Services.GetRequiredService<ImGuiEditorHost>().Draw);
#else
module.Run(host.Services, drawUi: null);
#endif
await host.StopAsync();
