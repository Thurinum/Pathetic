using Microsoft.Extensions.DependencyInjection;
using Pathetic.Renderer.Graph;

namespace Pathetic.Renderer.BlinnPhong;

public sealed class BlinnPhongRenderer : IRenderer
{
    public string Name => "BlinnPhong";

    public void ConfigureServices(IServiceCollection services)
    {
    }

    public void ConfigureRenderGraph(RenderGraphSpecBuilder graph)
    {
        graph.AddPass<BlinnPhongPass>();
    }
}
