using NeoVeldrid;
using Pathetic.Renderer.Graph;
using Pathetic.Renderer.Resources;
using Pathetic.Renderer.Shaders.Gpu.Bindings;

namespace Pathetic.Renderer.PathTracer;

public sealed class TemporalAccumulationPass(ConvergenceController convergence) : RenderPass
{
    public override string ShaderModuleName => TemporalAccumulation.ModuleName;

    public override IReadOnlyList<IResourceSpec> Resources { get; } =
    [
        new TextureSpec(TemporalAccumulation.AccumImage, PixelFormat.R32_G32_B32_A32_Float, TextureUsage.Sampled | TextureUsage.Storage, new AutoSize()),
        UniformBufferSpec.Of<Gpu.TemporalAccumulationParams>(TemporalAccumulation.Params),
    ];

    public override void Upload(RenderContext ctx, DeviceBuffer buffer, bool resized)
    {
        ConvergencePlan plan = convergence.GetPlan(ctx.FrameIndex, ctx.Resources.SceneRevision);

        ctx.Cmd.UpdateBuffer(buffer, 0, new Gpu.TemporalAccumulationParams
        {
            Reset = plan.ResetAccumulation ? 1u : 0u,
            MaxFrames = plan.MaxFrames,
        });
    }
}
