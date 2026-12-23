using Microsoft.Extensions.DependencyInjection;
using Pathetic.Editor.Progress;
using Pathetic.Editor.RenderPasses;
using Pathetic.Renderer.DI;

namespace Pathetic.Editor.DI;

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
