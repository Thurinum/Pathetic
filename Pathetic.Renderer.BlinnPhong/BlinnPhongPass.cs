using NeoVeldrid;
using Pathetic.Renderer.Graph;
using Pathetic.Renderer.Resources;

namespace Pathetic.Renderer.BlinnPhong;

public sealed class BlinnPhongPass(RenderDebugSettings debug) : RenderPass
{
    public override string ShaderModuleName => Pathetic.Renderer.Shaders.Gpu.Bindings.BlinnPhong.ModuleName;

    public override IReadOnlyList<IResourceSpec> Resources { get; } =
    [
        UniformBufferSpec.Of<Gpu.BlinnPhongParams>(Pathetic.Renderer.Shaders.Gpu.Bindings.BlinnPhong.Params),
    ];

    public override void Upload(RenderContext ctx, DeviceBuffer buffer, bool resized)
    {
        Gpu.BlinnPhongParams @params = new()
        {
            PlaneCount = ctx.Resources.GetElementCount(SceneBuffers.Planes),
            SphereCount = ctx.Resources.GetElementCount(SceneBuffers.Spheres),
            TriangleCount = ctx.Resources.GetElementCount(SceneBuffers.Triangles),
            BvhNodeCount = ctx.Resources.GetElementCount(SceneBuffers.BvhNodes),
            DisplayNormals = debug.DisplayNormals ? 1u : 0u,
            SmoothShading = debug.SmoothShading ? 1u : 0u,
            LightCount = ctx.Resources.GetElementCount(SceneBuffers.Lights),
        };
        ctx.Cmd.UpdateBuffer(buffer, 0, @params);
    }
}
