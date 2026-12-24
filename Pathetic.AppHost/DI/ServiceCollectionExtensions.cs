using Microsoft.Extensions.DependencyInjection;
using Pathetic.SceneGraph.DI;

namespace Pathetic.AppHost.DI;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppHost()
        {
            services.AddSceneGraph();
            services.AddSingleton<SceneLoop>();
            return services;
        }
    }
}
