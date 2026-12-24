using Microsoft.Extensions.DependencyInjection;
using Pathetic.Renderer.Graph;

namespace Pathetic.Renderer;

public interface IRenderer
{
    string Name { get; }

    void ConfigureServices(IServiceCollection services);

    void ConfigureRenderGraph(RenderGraphSpecBuilder graph);
}
