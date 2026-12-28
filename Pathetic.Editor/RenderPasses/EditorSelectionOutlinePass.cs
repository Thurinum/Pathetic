using Pathetic.Renderer.Graph;

namespace Pathetic.Editor.RenderPasses;

public sealed class EditorSelectionOutlinePass : RenderPass
{
    public override string ShaderModuleName => "EditorSelectionOutline";
}
