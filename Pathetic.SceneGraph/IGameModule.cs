using Microsoft.Extensions.DependencyInjection;
using NeoVeldrid;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.SceneGraph;

public interface IGameModule
{
    void ConfigureServices(IServiceCollection services);

    void Run(IServiceProvider services, Action<Scene, float, InputSnapshot>? drawUi);
}
