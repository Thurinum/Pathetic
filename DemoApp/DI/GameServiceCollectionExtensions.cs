using DemoApp.Input;
using DemoApp.Scenes;
using DemoApp.Scenes.Catalog;
using Microsoft.Extensions.DependencyInjection;
using DemoApp.Scenes.DI;
using Pathetic.AppHost.DI;
using Pathetic.Input.DI;
using Pathetic.Profiling.DI;
using Pathetic.Renderer;
using Pathetic.Renderer.BlinnPhong;
using Pathetic.Renderer.DI;
using Pathetic.Renderer.PathTracer;

namespace DemoApp.DI;

public static class GameServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddGame()
        {
            AddOptions<RendererOptions>(services);
            AddOptions<SceneOptions>(services);

            services.AddRenderer<PathTracerRenderer>();
            services.AddRenderer<BlinnPhongRenderer>();

            services.AddSceneRendering();

            services.AddAppHost();
            services.AddScene<DefaultScene>();
            services.AddScene<OneWeekendScene>();
            services.AddScene<SphereFieldScene>();
            services.AddScene<SphereflakeScene>();
            services.AddScene<CornellBoxScene>();
            services.AddProfiling();

            var inputActions = new InputActions();
            services.AddSingleton(inputActions);
            services.AddInputSystem(inputActions.All);

            services.AddSingleton<App>();
            return services;
        }
    }

    private static void AddOptions<T>(IServiceCollection services) where T : class, IConfig
    {
        services.AddOptions<T>()
            .BindConfiguration(T.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }
}
