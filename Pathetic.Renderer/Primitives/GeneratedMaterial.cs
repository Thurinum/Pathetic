namespace Pathetic.Renderer.Shaders.Gpu;

public partial record struct Material
{
    public readonly bool IsEmissive =>
        EmissionStrength > 0 && (Emission.R != 0 || Emission.G != 0 || Emission.B != 0);
}
