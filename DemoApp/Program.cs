using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using DemoApp;
using Pathetic.Renderer;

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

using var host = builder.Build();

await host.StartAsync();
module.Run(host.Services, drawUi: null);
await host.StopAsync();
return;
