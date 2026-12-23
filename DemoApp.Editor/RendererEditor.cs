using ImGuiNET;
using Microsoft.Extensions.Options;
using Pathetic.Renderer;
using Pathetic.Renderer.Tonemapping;

namespace Pathetic.App.Editor;

public sealed class RendererEditor(
    IOptions<TonemappingOptions> tonemapping) : Pathetic.EditorHost.Editor<RenderDebugSettings>
{
    private static readonly (Tonemapper Value, string Label)[] Tonemappers =
    [
        (Tonemapper.None, "None"),
        (Tonemapper.Reinhard, "Reinhard"),
        (Tonemapper.AGX, "AgX"),
    ];

    private static readonly string[] TonemapperLabels = Tonemappers.Select(t => t.Label).ToArray();

    public override string MenuPath => "View/Renderer";

    public override void Draw()
    {
        if (Target is null)
            return;

        RenderDebugSettings debug = Target;
        ImGui.Begin("Renderer");

        bool displayNormals = debug.DisplayNormals;
        if (ImGui.Checkbox("Display Normals", ref displayNormals))
            debug.DisplayNormals = displayNormals;

        bool smoothShading = debug.SmoothShading;
        if (ImGui.Checkbox("Smooth Shading", ref smoothShading))
            debug.SmoothShading = smoothShading;

        int tonemapper = Math.Max(0, Array.FindIndex(Tonemappers, t => t.Value == tonemapping.Value.Tonemapper));
        if (ImGui.Combo("Tonemapper", ref tonemapper, TonemapperLabels, TonemapperLabels.Length))
            tonemapping.Value.Tonemapper = Tonemappers[tonemapper].Value;

        float exposure = tonemapping.Value.Exposure;
        if (ImGui.SliderFloat("Exposure (EV)", ref exposure, -10.0f, 10.0f))
            tonemapping.Value.Exposure = exposure;

        ImGui.End();
    }
}
