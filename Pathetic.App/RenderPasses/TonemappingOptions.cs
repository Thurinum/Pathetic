using Pathetic.Renderer;

namespace Pathetic.App.RenderPasses;

public sealed record TonemappingOptions : IConfig
{
    public static string Section => "Tonemapping";

    public Tonemapper Tonemapper { get; set; } = Tonemapper.AGX;
    public float Exposure { get; set; } = 0;
}
