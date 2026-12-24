using NeoVeldrid;
using Pathetic.Renderer.Graph;
using Pathetic.Renderer.Resources;

namespace Pathetic.EditorHost.RenderPasses;

public sealed class EditorSelectionMaskPass : RenderPass
{
    public override string ShaderModuleName => "EditorSelectionMask";

    public override IReadOnlyList<IResourceSpec> Resources { get; } =
    [
        new TextureSpec(Gpu.Bindings.EditorSelectionMask.SelectionMask, PixelFormat.R32_UInt, TextureUsage.Sampled | TextureUsage.Storage, new AutoSize()),
        UniformBufferSpec.Of<Gpu.EditorSelectionMaskParams>(Gpu.Bindings.EditorSelectionMask.Params),
    ];

    public override void Upload(RenderContext ctx, DeviceBuffer buffer, bool resized)
    {
        uint count = ctx.Resources.GetElementCount(Gpu.Bindings.EditorSelectionMask.Selections);
        ctx.Cmd.UpdateBuffer(buffer, 0, new Gpu.EditorSelectionMaskParams { Count = count });
    }
}
