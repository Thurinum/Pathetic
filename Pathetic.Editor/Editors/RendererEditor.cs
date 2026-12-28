using Microsoft.Extensions.Options;
using Pathetic.Editor.Ui;
using Pathetic.Renderer;
using Pathetic.Renderer.Shaders.Gpu;
using Pathetic.Renderer.Tonemapping;

namespace Pathetic.Editor.Editors;

public sealed class RendererEditor(
    IOptions<TonemappingOptions> tonemapping) : Editor<RenderDebugSettings>
{
    private static readonly (Tonemapper Value, string Label)[] Tonemappers =
    [
        (Tonemapper.None, "None"),
        (Tonemapper.Reinhard, "Reinhard"),
        (Tonemapper.AGX, "AgX"),
    ];

    private static readonly string[] TonemapperLabels = [.. Tonemappers.Select(t => t.Label)];

    public override string MenuPath => "View/Renderer";

    public override void Build(EditorUi ui)
    {
        if (Target is null)
            return;

        RenderDebugSettings debug = Target;

        ui.Checkbox("Display Normals", () => debug.DisplayNormals, value => debug.DisplayNormals = value);
        ui.Checkbox("Smooth Shading", () => debug.SmoothShading, value => debug.SmoothShading = value);

        ui.Combo(
            "Tonemapper",
            TonemapperLabels,
            () => Math.Max(0, Array.FindIndex(Tonemappers, t => t.Value == tonemapping.Value.Tonemapper)),
            index => tonemapping.Value.Tonemapper = Tonemappers[index].Value);

        ui.SliderFloat(
            "Exposure (EV)",
            () => tonemapping.Value.Exposure,
            value => tonemapping.Value.Exposure = value,
            -10.0f,
            10.0f);
    }
}
