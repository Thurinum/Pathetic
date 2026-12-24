module Lighting;

import Materials;

public struct PreviousBounce
{
    public float3 Position;
    public float MaterialPdf;

    public static PreviousBounce Camera()
    {
        PreviousBounce bounce;
        bounce.Position = 0.0;
        bounce.MaterialPdf = 0.0;
        return bounce;
    }

    public bool CompetesWithLightSampling()
    {
        return MaterialPdf > 0.0;
    }
}

public float3 EmittedRadiance(Material material)
{
    return material.Emission.UnpackRgb() * material.EmissionStrength;
}

public float LightSolidAnglePdf(float distanceSquared, float cosLight, float lightArea, uint lightCount)
{
    return distanceSquared / (cosLight * (float)lightCount * lightArea);
}

public float PowerHeuristic(float pdf, float otherPdf)
{
    float ratio = otherPdf / pdf;
    return 1.0 / (1.0 + ratio * ratio);
}
