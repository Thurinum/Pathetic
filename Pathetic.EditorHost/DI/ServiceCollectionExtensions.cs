using Microsoft.Extensions.DependencyInjection;
using Pathetic.EditorHost.Progress;
using Pathetic.EditorHost.RenderPasses;
using Pathetic.Renderer.DI;

namespace Pathetic.EditorHost.DI;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddEditor()
        {
            services.AddSingleton<EditorMenu>();
            services.AddSingleton<SlowTaskService>();
            services.AddSingleton<ProgressOverlay>();
            services.AddSingleton<EditorRegistry>();
            services.AddSingleton<EditorHost>();
            services.AddRenderer(graph => graph
                .AddPass<EditorSelectionMaskPass>()
                .AddPass<EditorSelectionOutlinePass>());
            services.AddSnapshotBuffer<Gpu.PrimitiveRef>(Gpu.Bindings.EditorSelectionMask.Selections);
            return services;
        }
    }
}
