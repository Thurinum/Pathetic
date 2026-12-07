using System.ComponentModel.DataAnnotations;
using Pathetic.Renderer;

namespace DemoApp.RenderPasses;

public sealed record PathTracerOptions : IConfig
{
    public static string Section => "PathTracer";
    
    [Range(1, 64)] 
    public uint SamplesPerPixel { get; set; } = 4;

    [Range(1, 64)]
    public uint MovingSamplesPerPixel { get; set; } = 4;
    
    [Range(1, 10)]
    public uint MaxBounces { get; set; } = 8;
}