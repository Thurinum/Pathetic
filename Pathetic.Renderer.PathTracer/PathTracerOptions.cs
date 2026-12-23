using System.ComponentModel.DataAnnotations;

namespace Pathetic.Renderer.PathTracer;

public sealed record PathTracerOptions : IConfig
{
    public static string Section => "PathTracer";

    [Range(1, 64)]
    public uint SamplesPerPixel { get; set; } = 4;

    [Range(1, 64)]
    public uint MovingSamplesPerPixel { get; set; } = 4;
}
