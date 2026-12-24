using Microsoft.Extensions.DependencyInjection;
using Pathetic.Renderer.Assets;

namespace DemoApp.DI;

public static class SceneRenderingExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSceneRendering()
        {
            services.AddSingleton<ObjLoader>();
            return services;
        }
    }
}
