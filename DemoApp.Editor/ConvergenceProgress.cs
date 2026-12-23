using Pathetic.Editor;
using Pathetic.Editor.Progress;
using Pathetic.Renderer.PathTracer;

namespace Pathetic.App.Editor;

public sealed class ConvergenceProgress(
    ConvergenceController convergence,
    SlowTaskService tasks) : IEditorUpdate, IDisposable
{
    private SlowTask? _task;

    public void Update(float deltaTime)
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

    public void Dispose() => _task?.Cancel();
}
