using Microsoft.Extensions.Options;
using NeoVeldrid;
using Pathetic.Renderer.Graph;
using Pathetic.Renderer.Resources;
using Pathetic.Renderer.Shaders.Gpu;
using Pathetic.Renderer.Shaders.Gpu.Bindings;

namespace Pathetic.Renderer.Tonemapping;

public sealed class TonemapPass(IOptions<TonemappingOptions> options) : RenderPass
{
    public override string ShaderModuleName => Tonemap.ModuleName;

    public override IReadOnlyList<IResourceSpec> Resources { get; } =
    [
        UniformBufferSpec.Of<TonemapParams>(Tonemap.Params),
    ];

    public override void Upload(RenderContext ctx, DeviceBuffer buffer, bool resized)
    {
        TonemappingOptions value = options.Value;
        ctx.Cmd.UpdateBuffer(buffer, 0, new TonemapParams
        {
            Tonemapper = value.Tonemapper,
            Exposure = value.Exposure,
        });
    }
}
