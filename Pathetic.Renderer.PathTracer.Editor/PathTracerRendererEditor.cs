using Microsoft.Extensions.Options;
using Pathetic.Editor.Ui;

namespace Pathetic.Renderer.PathTracer.Editor;

public sealed class PathTracerRendererEditor(
    IOptions<PathTracerOptions> pathTracer,
    IOptions<TemporalAccumulationOptions> temporalAccumulation,
    ConvergenceController convergence) : Pathetic.Editor.Editor
{
    private const int MaxSampleBudget = 1_000_000;
    private const int MaxMovingSamplesPerPixel = 4096;
    private const int MaxSamplesPerPixel = 64;

    public override string MenuPath => "View/Path Tracer";

    public override void Build(EditorUi ui)
    {
        ui.Checkbox(
            "Temporal Accumulation",
            () => temporalAccumulation.Value.Enabled,
            value => temporalAccumulation.Value.Enabled = value);

        ui.DragInt(
            "Sample Budget",
            () => (int)Math.Clamp(temporalAccumulation.Value.SampleBudget, 0u, MaxSampleBudget),
            value => temporalAccumulation.Value.SampleBudget = (uint)Math.Clamp(value, 0, MaxSampleBudget),
            speed: 16.0f,
            min: 0,
            max: MaxSampleBudget,
            format: value => value == 0 ? "∞" : "%d");
        ui.Tooltip("0 = auto (unlimited)");

        ui.DragInt(
            "Moving SPP",
            () => (int)Math.Clamp(pathTracer.Value.MovingSamplesPerPixel, 1u, MaxMovingSamplesPerPixel),
            value => pathTracer.Value.MovingSamplesPerPixel = (uint)Math.Clamp(value, 1, MaxMovingSamplesPerPixel),
            speed: 1.0f,
            min: 1,
            max: MaxMovingSamplesPerPixel);
        ui.Tooltip("Samples per pixel while the camera or scene is changing");

        ui.DragInt(
            "SPP",
            () => (int)Math.Clamp(pathTracer.Value.SamplesPerPixel, 1u, MaxSamplesPerPixel),
            value =>
            {
                pathTracer.Value.SamplesPerPixel = (uint)Math.Clamp(value, 1, MaxSamplesPerPixel);
                convergence.Invalidate();
            },
            speed: 1.0f,
            min: 1,
            max: MaxSamplesPerPixel);
        ui.Tooltip("Samples per pixel for a still frame (max 64)");
    }
}
