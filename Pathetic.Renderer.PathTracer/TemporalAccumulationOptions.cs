using System.ComponentModel.DataAnnotations;

namespace Pathetic.Renderer.PathTracer;

public sealed record TemporalAccumulationOptions : IConfig
{
    public static string Section => "TAA";

    public bool Enabled { get; set; }

    [Range(0, 1_000_000)]
    public uint SampleBudget { get; set; } = 1024;
}
