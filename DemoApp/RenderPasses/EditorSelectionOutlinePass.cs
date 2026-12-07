using Pathetic.Renderer.Graph;

namespace DemoApp.RenderPasses;

public sealed class EditorSelectionOutlinePass : RenderPass
{
    public override string ShaderModuleName => "EditorSelectionOutline";
}
