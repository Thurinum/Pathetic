using NeoVeldrid;
using Pathetic.Renderer.Graph;
using Pathetic.Renderer.Resources;
using Bindings = Pathetic.Renderer.Shaders.Gpu.Bindings;

namespace Pathetic.Renderer.PathTracer;

public sealed class PathTracerPass(ConvergenceController convergence, RenderDebugSettings debug) : RenderPass
{
    // @TODO: We can probably generate this altogether. 
    public override string ShaderModuleName => Bindings.PathTracer.ModuleName;

    public override IReadOnlyList<IResourceSpec> Resources { get; } =
    [
        new TextureSpec(Bindings.PathTracer.PathTracerColor, PixelFormat.R32_G32_B32_A32_Float, TextureUsage.Sampled | TextureUsage.Storage, new AutoSize()),
        UniformBufferSpec.Of<Gpu.PathTracerParams>(Bindings.PathTracer.Params),
    ];

    public override void Upload(RenderContext ctx, DeviceBuffer buffer, bool resized)
    {
        ConvergencePlan plan = convergence.GetPlan(ctx.FrameIndex, ctx.Resources.SceneRevision);
        Enabled = plan.RunPathTracer;

        Gpu.PathTracerParams @params = new()
        {
            PlaneCount = ctx.Resources.GetElementCount(SceneBuffers.Planes),
            SphereCount = ctx.Resources.GetElementCount(SceneBuffers.Spheres),
            TriangleCount = ctx.Resources.GetElementCount(SceneBuffers.Triangles),
            SamplesPerPixel = plan.SamplesPerPixel,
            BvhNodeCount = ctx.Resources.GetElementCount(SceneBuffers.BvhNodes),
            DisplayNormals = debug.DisplayNormals ? 1u : 0u,
            SmoothShading = debug.SmoothShading ? 1u : 0u,
            LightCount = ctx.Resources.GetElementCount(SceneBuffers.Lights),
        };
        ctx.Cmd.UpdateBuffer(buffer, 0, @params);
    }
}
