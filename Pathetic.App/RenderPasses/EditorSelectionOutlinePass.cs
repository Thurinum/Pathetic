using Pathetic.Renderer.Graph;

namespace Pathetic.App.RenderPasses;

public sealed class EditorSelectionOutlinePass : RenderPass
{
    public override string ShaderModuleName => "EditorSelectionOutline";
}
