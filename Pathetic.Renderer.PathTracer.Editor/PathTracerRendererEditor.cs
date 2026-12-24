using ImGuiNET;
using Microsoft.Extensions.Options;

namespace Pathetic.Renderer.PathTracer.Editor;

public sealed class PathTracerRendererEditor(
    IOptions<PathTracerOptions> pathTracer,
    IOptions<TemporalAccumulationOptions> temporalAccumulation,
    ConvergenceController convergence) : Pathetic.EditorHost.Editor
{
    public override string MenuPath => "View/Path Tracer";

    public override void Draw()
    {
        ImGui.Begin("Path Tracer");

        bool enabled = temporalAccumulation.Value.Enabled;
        if (ImGui.Checkbox("Temporal Accumulation", ref enabled))
            temporalAccumulation.Value.Enabled = enabled;

        int sampleBudget = (int)Math.Clamp(temporalAccumulation.Value.SampleBudget, 0u, 1_000_000u);
        if (ImGui.DragInt("Sample Budget", ref sampleBudget, 16.0f, 0, 1_000_000, sampleBudget == 0 ? "∞" : "%d"))
            temporalAccumulation.Value.SampleBudget = (uint)sampleBudget;

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("0 = auto (unlimited)");

        int movingSpp = (int)Math.Clamp(pathTracer.Value.MovingSamplesPerPixel, 1u, 4096u);
        if (ImGui.DragInt("Moving SPP", ref movingSpp, 1.0f, 1, 4096))
            pathTracer.Value.MovingSamplesPerPixel = (uint)movingSpp;

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Samples per pixel while the camera or scene is changing");

        int samplesPerPixel = (int)Math.Clamp(pathTracer.Value.SamplesPerPixel, 1u, 64u);
        if (ImGui.DragInt("SPP", ref samplesPerPixel, 1.0f, 1, 64))
        {
            pathTracer.Value.SamplesPerPixel = (uint)samplesPerPixel;
            convergence.Invalidate();
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Samples per pixel for a still frame (max 64)");

        ImGui.End();
    }
}
