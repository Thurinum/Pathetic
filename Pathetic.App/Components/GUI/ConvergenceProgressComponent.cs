using Pathetic.App.RenderPasses;
using Pathetic.SceneGraph.Components;
using Pathetic.SceneGraph.Editor;

namespace Pathetic.App.Components.GUI;

public sealed class ConvergenceProgressComponent(
    ConvergenceController convergence,
    SlowTaskService tasks) : Component
{
    private SlowTask? _task;

    protected override void Update(float deltaTime)
    {
        ConvergencePlan plan = convergence.Plan;
        if (!plan.ResetAccumulation)
            return;

        _task?.Cancel();
        _task = null;

        if (plan.MaxFrames == 0)
            return;

        int samplesPerPixel = (int)plan.SamplesPerPixel;
        int maxSamples = (int)Math.Min(plan.MaxFrames * samplesPerPixel, int.MaxValue);

        void ProgressCallback(ref int value) => value = (int)Math.Min(convergence.FramesSinceReset * samplesPerPixel, int.MaxValue);
        _task = new SlowTask("Accumulation", ProgressCallback, maxSamples, "spp");

        tasks.AddTask(_task);
    }

    protected override void Cleanup() => _task?.Cancel();
}
