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
            PlaneCount = ctx.Resources.GetElementCount(Gpu.Bindings.BlinnPhong.Planes),
            SphereCount = ctx.Resources.GetElementCount(Gpu.Bindings.BlinnPhong.Spheres),
            TriangleCount = ctx.Resources.GetElementCount(Gpu.Bindings.BlinnPhong.Triangles),
            BvhNodeCount = ctx.Resources.GetElementCount(Gpu.Bindings.BlinnPhong.BvhNodes),
            DisplayNormals = debug.DisplayNormals ? 1u : 0u,
            SmoothShading = debug.SmoothShading ? 1u : 0u,
            LightCount = ctx.Resources.GetElementCount(Gpu.Bindings.BlinnPhong.Lights),
        };
        ctx.Cmd.UpdateBuffer(buffer, 0, @params);
    }
}
