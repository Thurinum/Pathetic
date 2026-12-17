using NeoVeldrid;

namespace Pathetic.App.Components;

public static class MaterialExtensions
{
    extension(Gpu.Material)
    {
        public static Gpu.Material Default => new()
        {
            Albedo = new RgbaByte(128, 128, 128, 255),
            EmissionStrength = 1.0f,
            Type = Gpu.MaterialType.Diffuse,
            IndexOfRefraction = 1.5f,
            Roughness = 0.0f,
        };
    }
}
