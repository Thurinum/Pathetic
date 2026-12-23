using DemoApp.Components.Camera;
using DemoApp.Input;
using DemoApp.RenderPasses;
using DemoApp.Scenes;
using DemoApp.Scenes.Catalog;
using Microsoft.Extensions.DependencyInjection;
using DemoApp.Scenes.DI;
using Pathetic.Input.DI;
using Pathetic.Profiling.DI;
using Pathetic.Renderer;
using Pathetic.Renderer.BlinnPhong;
using Pathetic.Renderer.DI;
using Pathetic.Renderer.PathTracer;
using Pathetic.SceneGraph.DI;

namespace DemoApp.DI;

public static class GameServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddGame()
        {
            AddOptions<RendererOptions>(services);
            AddOptions<SceneOptions>(services);
            AddOptions<CameraOptions>(services);

            services.AddSingleton<RaycastService>();

            services.AddRenderer<PathTracerRenderer>();
            services.AddRenderer<BlinnPhongRenderer>();
            services.AddRenderer(graph => graph
                .AddPass<RaycastPass>()
                .AddPass<EditorSelectionMaskPass>()
                .AddPass<EditorSelectionOutlinePass>());

            services.AddSceneRendering();
            services.AddSnapshotBuffer<Gpu.PrimitiveRef>(Gpu.Bindings.EditorSelectionMask.Selections);
            services.AddWritableBuffer<Gpu.RaycastHit>(Gpu.Bindings.Raycast.RaycastHits);

            services.AddSceneGraph();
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
