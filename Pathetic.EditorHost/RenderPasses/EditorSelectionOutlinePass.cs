using Pathetic.Renderer.Graph;

namespace Pathetic.EditorHost.RenderPasses;

public sealed class EditorSelectionOutlinePass : RenderPass
{
    public override string ShaderModuleName => "EditorSelectionOutline";
}
