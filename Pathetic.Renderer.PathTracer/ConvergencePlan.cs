namespace Pathetic.Renderer.PathTracer;

public readonly record struct ConvergencePlan(
    bool RunPathTracer,
    bool ResetAccumulation,
    uint SamplesPerPixel,
    uint MaxFrames);
