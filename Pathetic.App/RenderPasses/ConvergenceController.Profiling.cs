namespace Pathetic.App.RenderPasses;

// Everything here only exists to be shown by the profiler.
public sealed partial class ConvergenceController
{
    [ProfileTag("convergence.spp")]
    internal uint SamplesPerPixel => Plan.SamplesPerPixel;

    [ProfileTag("convergence.frames")]
    internal uint FramesSinceReset { get; private set; }

    [ProfileTag("convergence.max_frames")]
    internal uint MaxFrames => Plan.MaxFrames;

    [ProfileTag("convergence.reset")]
    internal bool IsResetting => Plan.ResetAccumulation;

    [ProfileTag("convergence.path_tracing")]
    internal bool IsPathTracing => Plan.RunPathTracer;
}
