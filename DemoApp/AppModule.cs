using Microsoft.Extensions.DependencyInjection;
using NeoVeldrid;
using DemoApp.DI;
using Pathetic.SceneGraph;
using Pathetic.SceneGraph.Scenes;

namespace DemoApp;

public sealed class AppModule : IGameModule
{
    public void ConfigureServices(IServiceCollection services) => services.AddGame();

    public void Run(IServiceProvider services, Action<Scene, float, InputSnapshot>? drawUi)
        => services.GetRequiredService<App>().Run(drawUi);
}
