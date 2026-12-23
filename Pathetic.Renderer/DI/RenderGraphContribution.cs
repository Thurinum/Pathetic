using Pathetic.Renderer.Graph;

namespace Pathetic.Renderer.DI;

internal sealed class RenderGraphContribution(Action<RenderGraphSpecBuilder> configure)
{
    public void Configure(RenderGraphSpecBuilder builder)
    {
        configure(builder);
    }
}
