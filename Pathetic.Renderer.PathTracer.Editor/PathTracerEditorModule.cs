using Microsoft.Extensions.DependencyInjection;
using Pathetic.Editor;

namespace Pathetic.Renderer.PathTracer.Editor;

public sealed class PathTracerEditorModule : IEditorModule
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IEditorUpdate, ConvergenceProgress>();
    }
}
