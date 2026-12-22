module Materials;

import CPUType;
import Random;

[CPUTypeRef("NeoVeldrid")]
public struct RgbaByte
{
    public uint Packed;

    public float3 UnpackRgb()
    {
        return float3(float(Packed & 0xFFu), float((Packed >> 8) & 0xFFu), float((Packed >> 16) & 0xFFu)) / 255.0f;
    }
}

public enum MaterialType
{
    Diffuse = 0u,
    Mirror = 1u,
    Dielectric = 2u,
    RoughConductor = 3u,
}

[CPUType]
public struct Material
{
    public RgbaByte Albedo;
    public RgbaByte Emission;
    public float EmissionStrength;
    public MaterialType Type;
    public float IndexOfRefraction;
    public float Roughness;
    public RgbaByte NormalIncidenceReflectance;
}

public struct MaterialSample
{
    public float3 Wi;
    public float3 W;
    public float Pdf;
    public uint IsIdeal;
}

float3 FaceForward(float3 n, float3 wo)
{
    return dot(n, wo) < 0.0 ? -n : n;
}

void BuildTangentFrame(float3 n, out float3 tangent, out float3 bitangent)
{
    float3 axis = abs(n.z) < 0.999 ? float3(0.0, 0.0, 1.0) : float3(0.0, 1.0, 0.0);
    tangent = normalize(cross(axis, n));
    bitangent = cross(n, tangent);
}

float FresnelSchlick(float f0, float cosTheta)
{
    float oneMinusCosTheta = 1.0 - clamp(cosTheta, 0.0, 1.0);
    float fresnelWeight = pow(oneMinusCosTheta, 5.0);
    return f0 + (1.0 - f0) * fresnelWeight;
}

float3 FresnelSchlick(float3 f0, float cosTheta)
{
    return float3(
        FresnelSchlick(f0.x, cosTheta),
        FresnelSchlick(f0.y, cosTheta),
        FresnelSchlick(f0.z, cosTheta)
    );
}

float GgxDistribution(float alpha, float cosTheta)
{
    float alphaSquared = alpha * alpha;
    float cosThetaSquared = cosTheta * cosTheta;
    float denominator = 1.0 + (alphaSquared - 1.0) * cosThetaSquared;
    return alphaSquared / (float.getPi() * denominator * denominator);
}

float SmithG1(float alpha, float cosTheta)
{
    float alphaSquared = alpha * alpha;
    float cosThetaSquared = cosTheta * cosTheta;
    float root = sqrt(alphaSquared + (1.0 - alphaSquared) * cosThetaSquared);
    return (2.0 * cosTheta) / (cosTheta + root);
}

float SmithG(float alpha, float cosThetaI, float cosThetaO)
{
    return SmithG1(alpha, cosThetaI) * SmithG1(alpha, cosThetaO);
}

public bool IsIdeal(Material material)
{
    return material.Type == MaterialType.Mirror
        || material.Type == MaterialType.Dielectric
        || (material.Type == MaterialType.RoughConductor && material.Roughness < 1e-3);
}

public float3 Eval(Material material, float3 P, float3 n, float3 wo, float3 wi)
{
    if (material.Type == MaterialType.Diffuse)
    {
        if (dot(n, wo) <= 0.0 || dot(n, wi) <= 0.0)
            return 0.0;

        return material.Albedo.UnpackRgb() / float.getPi();
    }

    if (material.Type != MaterialType.RoughConductor || material.Roughness < 1e-3)
        return 0.0;

    n = FaceForward(n, wo);
    float cosThetaO = dot(n, wo);
    float cosThetaI = dot(n, wi);
    if (cosThetaO <= 0.0 || cosThetaI <= 0.0)
        return 0.0;

    float3 halfVector = wi + wo;
    float halfVectorLengthSquared = dot(halfVector, halfVector);
    if (halfVectorLengthSquared <= 1e-12)
        return 0.0;

    float3 m = halfVector / sqrt(halfVectorLengthSquared);
    float cosThetaM = dot(n, m);
    if (cosThetaM <= 0.0)
        return 0.0;

    float alpha = clamp(material.Roughness, 0.0, 1.0);
    float3 f0 = material.NormalIncidenceReflectance.UnpackRgb();
    float3 fresnel = FresnelSchlick(f0, dot(wo, m));
    float distribution = GgxDistribution(alpha, cosThetaM);
    float geometry = SmithG(alpha, cosThetaI, cosThetaO);
    return distribution * fresnel * geometry / (4.0 * cosThetaI * cosThetaO);
}

public float Pdf(Material material, float3 P, float3 n, float3 wo, float3 wi)
{
    if (material.Type == MaterialType.Diffuse)
    {
        if (dot(n, wo) <= 0.0 || dot(n, wi) <= 0.0)
            return 0.0;

        return dot(n, wi) / float.getPi();
    }

    if (material.Type != MaterialType.RoughConductor || material.Roughness < 1e-3)
        return 0.0;

    n = FaceForward(n, wo);
    if (dot(n, wo) <= 0.0 || dot(n, wi) <= 0.0)
        return 0.0;

    float3 halfVector = wi + wo;
    float halfVectorLengthSquared = dot(halfVector, halfVector);
    if (halfVectorLengthSquared <= 1e-12)
        return 0.0;

    float3 m = halfVector / sqrt(halfVectorLengthSquared);
    float cosThetaM = dot(n, m);
    float cosThetaOM = abs(dot(wo, m));
    if (cosThetaM <= 0.0 || cosThetaOM <= 1e-12)
        return 0.0;

    float alpha = clamp(material.Roughness, 0.0, 1.0);
    return GgxDistribution(alpha, cosThetaM) * cosThetaM / (4.0 * cosThetaOM);
}

public MaterialSample Sample(Material material, float3 P, float3 n, float3 normalExt, float3 wo, inout Rng rng)
{
    MaterialSample result;
    result.Wi = 0.0;
    result.W = 0.0;
    result.Pdf = 0.0;
    result.IsIdeal = 0u;

    float3 albedo = material.Albedo.UnpackRgb();
    if (material.Type == MaterialType.Mirror)
    {
        result.Wi = normalize(reflect(-wo, n));
        result.W = albedo;
        result.Pdf = 1.0;
        result.IsIdeal = 1u;
        return result;
    }

    if (material.Type == MaterialType.Dielectric)
    {
        float3 incident = -wo;
        bool entering = dot(wo, normalExt) > 0.0;
        float etaIncident = entering ? 1.0 : material.IndexOfRefraction;
        float etaTransmitted = entering ? material.IndexOfRefraction : 1.0;
        float eta = etaIncident / etaTransmitted;
        float cosIncident = clamp(dot(wo, n), 0.0, 1.0);
        float sinTransmittedSquared = eta * eta * max(0.0, 1.0 - cosIncident * cosIncident);

        float r0 = (etaIncident - etaTransmitted) / (etaIncident + etaTransmitted);
        r0 *= r0;
        float fresnel = FresnelSchlick(r0, cosIncident);

        result.IsIdeal = 1u;
        result.Pdf = 1.0;
        if (sinTransmittedSquared >= 1.0 || rng.Next() < fresnel)
        {
            result.Wi = normalize(reflect(incident, n));
            result.W = albedo;
        }
        else
        {
            float cosTransmitted = sqrt(1.0 - sinTransmittedSquared);
            result.Wi = normalize(eta * incident + (eta * cosIncident - cosTransmitted) * n);
            result.W = albedo * eta * eta;
        }

        return result;
    }

    if (material.Type == MaterialType.RoughConductor)
    {
        float3 surfaceNormal = FaceForward(n, wo);
        float3 geometricNormal = FaceForward(normalExt, wo);
        float cosThetaO = dot(surfaceNormal, wo);
        if (cosThetaO <= 0.0)
            return result;

        float alpha = clamp(material.Roughness, 0.0, 1.0);
        float3 f0 = material.NormalIncidenceReflectance.UnpackRgb();
        if (alpha < 1e-3)
        {
            result.Wi = reflect(-wo, surfaceNormal);
            result.W = FresnelSchlick(f0, cosThetaO);
            result.Pdf = 1.0;
            result.IsIdeal = 1u;
            return result;
        }

        float u1 = rng.Next();
        float u2 = rng.Next();
        float alphaSquared = alpha * alpha;
        float cosThetaM = sqrt(max(0.0, (1.0 - u1) / (1.0 + (alphaSquared - 1.0) * u1)));
        float sinThetaM = sqrt(max(0.0, 1.0 - cosThetaM * cosThetaM));
        float psi = 2.0 * float.getPi() * u2;

        float3 tangent;
        float3 bitangent;
        BuildTangentFrame(surfaceNormal, tangent, bitangent);
        float3 m = sinThetaM * cos(psi) * tangent +
            sinThetaM * sin(psi) * bitangent +
            cosThetaM * surfaceNormal;
        float cosThetaOM = dot(wo, m);
        if (cosThetaOM <= 0.0)
            return result;

        result.Wi = reflect(-wo, m);
        float cosThetaI = dot(surfaceNormal, result.Wi);
        float cosThetaGM = dot(geometricNormal, result.Wi);
        if (cosThetaI <= 0.0 || cosThetaGM <= 0.0)
        {
            result.Wi = 0.0;
            return result;
        }

        float cosThetaMActual = dot(surfaceNormal, m);
        if (cosThetaMActual <= 0.0)
        {
            result.Wi = 0.0;
            return result;
        }
        float3 fresnel = FresnelSchlick(f0, cosThetaOM);
        float geometry = SmithG(alpha, cosThetaI, cosThetaO);
        result.Pdf = GgxDistribution(alpha, cosThetaMActual) * cosThetaMActual /
            (4.0 * abs(cosThetaOM));
        result.W = fresnel * geometry * abs(cosThetaOM) /
            (cosThetaO * cosThetaMActual);
        return result;
    }

    result.Wi = RandomBounceDirection(n, rng);
    result.Pdf = Pdf(material, P, n, wo, result.Wi);
    if (result.Pdf > 0.0)
        result.W = Eval(material, P, n, wo, result.Wi) * max(0.0, dot(n, result.Wi)) / result.Pdf;
    return result;
}
