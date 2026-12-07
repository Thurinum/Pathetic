using Microsoft.Extensions.DependencyInjection;
using Pathetic.SceneGraph.Components;
using Pathetic.SceneGraph.Editor;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.SceneGraph.DI;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSceneGraph()
        {
            services.AddSingleton<ComponentFactory>();
            services.AddSingleton<SceneManager>();
            services.AddSingleton<SceneLoop>();
            services.AddSingleton<SlowTaskService>();
            return services;
        }
    }
}
