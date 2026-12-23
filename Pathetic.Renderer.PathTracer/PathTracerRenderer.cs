using Microsoft.Extensions.DependencyInjection;
using Pathetic.Renderer.Graph;

namespace Pathetic.Renderer.PathTracer;

public sealed class PathTracerRenderer : IRenderer
{
    public string Name => "PathTracer";

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddOptions<PathTracerOptions>()
            .BindConfiguration(PathTracerOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<TemporalAccumulationOptions>()
            .BindConfiguration(TemporalAccumulationOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<ConvergenceController>();
    }

    public void ConfigureRenderGraph(RenderGraphSpecBuilder graph)
    {
        graph.AddPass<PathTracerPass>()
            .AddPass<TemporalAccumulationPass>();
    }
}
