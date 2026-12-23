using NeoVeldrid;
using Pathetic.Renderer.Buffers;
using Pathetic.Renderer.Graph;
using Pathetic.Renderer.Resources;

namespace Pathetic.Renderer.Raycast;

public sealed class RaycastPass(RaycastService service, GpuReadback<Gpu.RaycastHit> readback) : RenderPass
{
    public override string ShaderModuleName => Gpu.Bindings.Raycast.ModuleName;

    public override IReadOnlyList<IResourceSpec> Resources { get; } =
    [
        UniformBufferSpec.Of<Gpu.RaycastParams>(Gpu.Bindings.Raycast.RaycastParams)
    ];

    protected override (uint x, uint y) DispatchSize(RenderContext ctx) => (1, 1);

    public override void Upload(RenderContext ctx, DeviceBuffer buffer, bool resized)
    {
        // Publish the previous frame's hit before arming this frame's copy.
        service.Poll();

        Enabled = service.HasWork;
        if (!Enabled)
            return;

        Gpu.Ray request = service.Request;
        Gpu.RaycastParams data = new()
        {
            Origin = request.Origin,
            Direction = request.Direction,
            PlaneCount = ctx.Resources.GetElementCount(Gpu.Bindings.Raycast.Planes),
            SphereCount = ctx.Resources.GetElementCount(Gpu.Bindings.Raycast.Spheres),
            TriangleCount = ctx.Resources.GetElementCount(Gpu.Bindings.Raycast.Triangles),
        };
        ctx.Cmd.UpdateBuffer(buffer, 0, data);
    }

    protected override void PostExecute(RenderContext ctx, PassRenderState state)
    {
        if (!service.AwaitingResult || readback.Pending)
            return;

        readback.RecordCopy(ctx.Cmd);
    }
}
