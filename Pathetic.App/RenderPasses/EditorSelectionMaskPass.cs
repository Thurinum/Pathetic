using System.Runtime.InteropServices;
using NeoVeldrid;
using Pathetic.Renderer.Graph;
using Pathetic.Renderer.Resources;

namespace Pathetic.App.RenderPasses;

[StructLayout(LayoutKind.Sequential, Size = 8)]
public record struct SelectionEntry
{
    public uint Primitive;
    public uint Index;
}

public sealed class EditorSelectionMaskPass : RenderPass
{
    [StructLayout(LayoutKind.Sequential, Size = 16)]
    private struct Params
    {
        public uint Count;
    }

    public override string ShaderModuleName => "EditorSelectionMask";

    public override IReadOnlyList<IResourceSpec> Resources { get; } =
    [
        new TextureSpec(Gpu.Bindings.EditorSelectionMask.SelectionMask, PixelFormat.R32_UInt, TextureUsage.Sampled | TextureUsage.Storage, new AutoSize()),
        UniformBufferSpec.Of<Params>(Gpu.Bindings.EditorSelectionMask.Params),
    ];

    public override void Upload(RenderContext ctx, DeviceBuffer buffer, bool resized)
    {
        uint count = ctx.Resources.GetElementCount(Gpu.Bindings.EditorSelectionMask.Selections);
        ctx.Cmd.UpdateBuffer(buffer, 0, new Params { Count = count });
    }
}
