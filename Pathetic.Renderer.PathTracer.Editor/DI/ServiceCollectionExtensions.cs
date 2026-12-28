using Microsoft.Extensions.DependencyInjection;
using Pathetic.Editor;

namespace Pathetic.Renderer.PathTracer.Editor.DI;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddPathTracerEditor()
        {
            services.AddSingleton<Pathetic.Editor.Editor, PathTracerRendererEditor>();
            services.AddSingleton<IEditorUpdate, ConvergenceProgress>();
            return services;
        }
    }
}
