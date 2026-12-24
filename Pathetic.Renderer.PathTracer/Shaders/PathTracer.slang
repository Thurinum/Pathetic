module PathTracer;

import CPUType;

import Primitives;
import Materials;
import Lighting;
import Camera;
import Random;
import Accumulation;
import Environment;
import FrameState;
import Bvh;

#include "ProfileCounters.slang"

[CPUType("PathTracerParams")]
struct Params
{
    uint PlaneCount;
    uint SphereCount;
    uint TriangleCount;
    uint SamplesPerPixel;
    uint BvhNodeCount;
    uint DisplayNormals;
    uint SmoothShading;
    uint LightCount;
}

struct BvhStackEntry
{
    uint Node;
    float Near;
};

RWTexture2D<float4> pathTracerColor;
ConstantBuffer<Camera> camera;
StructuredBuffer<Plane> planes;
StructuredBuffer<Sphere> spheres;
StructuredBuffer<Triangle> triangles;
StructuredBuffer<Material> materials;
ConstantBuffer<Params> params;
StructuredBuffer<BvhNode> bvhNodes;
StructuredBuffer<BvhPrimitiveRef> bvhPrimitiveRefs;
StructuredBuffer<BvhPrimitiveRef> lights;

public HitResult TraceBvh(Ray ray, float maxDistance, bool anyHit)
{
    if (params.BvhNodeCount == 0)
        return HitResult.Miss();

    HitResult bestHit = HitResult.Miss();
    float bestT = maxDistance;

    // Check if there is an intersection with the BVH at all
    BvhIntersection rootIntersection = bvhNodes[BvhNode.Root].Intersects(ray, 1e-4, bestT);
    PROFILE_ADD(BoxTests, 1);
    if (!rootIntersection.Hit)
    {
        PROFILE_ADD(RootMisses, 1);
        return bestHit;
    }

    BvhStackEntry stack[64];
    uint stackSize = 0;
    stack[stackSize++] = { BvhNode.Root, rootIntersection.Near };

    while (stackSize > 0)
    {
        PROFILE_MAX(MaxStackDepth, stackSize);
        BvhStackEntry entry = stack[--stackSize];

        // Discard nodes whose entry point is past the closest hit found so far
        if (entry.Near > bestT)
            continue;

        BvhNode node = bvhNodes[entry.Node];
        PROFILE_ADD(NodeVisits, 1);

        if (node.PrimitiveCount > 0)
        {
            for (uint i = 0; i < node.PrimitiveCount; ++i)
            {
                PROFILE_ADD(PrimitiveTests, 1);
                BvhPrimitiveRef primitive = bvhPrimitiveRefs[node.FirstPrimitive + i];

                HitResult hit = HitResult.Miss();
                switch (primitive.Type)
                {
                    case PrimitiveType.Plane:
                        hit = IntersectPlane(ray.Origin, ray.Direction, planes[primitive.Index], 1e-4, bestT);
                        break;
                    case PrimitiveType.Sphere:
                        hit = IntersectSphere(ray.Origin, ray.Direction, spheres[primitive.Index], 1e-4, bestT);
                        break;
                    case PrimitiveType.Triangle:
                        hit = IntersectTriangle(ray.Origin, ray.Direction, triangles[primitive.Index], 1e-4, bestT);
                        break;
                }

                if (hit.IsHit() && hit.T < bestT)
                {
                    bestT = hit.T;
                    bestHit = hit;
                    bestHit.Index = primitive.Index;

                    if (anyHit)
                        return bestHit;
                }
            }

            continue;
        }

        PROFILE_ADD(BoxTests, 2);
        BvhIntersection leftIntersection = bvhNodes[node.Left].Intersects(ray, 1e-4, bestT);
        BvhIntersection rightIntersection = bvhNodes[node.Right].Intersects(ray, 1e-4, bestT);

        if (leftIntersection.Hit && !rightIntersection.Hit)
        {
            stack[stackSize++] = { node.Left, leftIntersection.Near };
        }
        else if (!leftIntersection.Hit && rightIntersection.Hit)
        {
            stack[stackSize++] = { node.Right, rightIntersection.Near };
        }
        else if (leftIntersection.Hit && rightIntersection.Hit)
        {
            // Put nearest intersection on the stack last
            bool leftIsNearer = leftIntersection.Near < rightIntersection.Near;
            stack[stackSize++] = { leftIsNearer ? node.Right : node.Left, leftIsNearer ? rightIntersection.Near : leftIntersection.Near };
            stack[stackSize++] = { leftIsNearer ? node.Left : node.Right, leftIsNearer ? leftIntersection.Near : rightIntersection.Near };
        }
    }

    return bestHit;
}

SurfaceSample SamplePrimitive(PrimitiveType primitiveType, uint primitiveIndex, float2 randomNumbers)
{
    switch (primitiveType)
    {
        case PrimitiveType.Sphere:
            return spheres[primitiveIndex].Sample(randomNumbers);
        case PrimitiveType.Plane:
            return planes[primitiveIndex].Sample(randomNumbers);
        case PrimitiveType.Triangle:
            return triangles[primitiveIndex].Sample(randomNumbers);
        default:
            return {};
    }
}

float PrimitiveArea(PrimitiveType primitiveType, uint primitiveIndex)
{
    return SamplePrimitive(primitiveType, primitiveIndex, 0.0).Area;
}

SurfaceSample SampleLight(inout Rng rng)
{
    uint lightSelection = min((uint)(rng.Next() * params.LightCount), params.LightCount - 1);
    BvhPrimitiveRef light = lights[lightSelection];
    return SamplePrimitive(light.Type, light.Index, float2(rng.Next(), rng.Next()));
}

bool IsOccluded(float3 origin, float3 target)
{
    float3 toTarget = target - origin;
    float distance = length(toTarget);
    Ray ray = { origin, toTarget / distance };
    return TraceBvh(ray, distance - 1e-3, true).IsHit();
}

float3 EstimateDirectLight(Material material, float3 position, float3 shadingNormal, float3 geometricNormal, float3 outgoingDirection, inout Rng rng)
{
    SurfaceSample lightPoint = SampleLight(rng);

    float3 toLight = lightPoint.Position - position;
    float distanceSquared = dot(toLight, toLight);
    float3 incomingDirection = toLight * rsqrt(distanceSquared);
    float cosLight = dot(lightPoint.Normal, -incomingDirection);
    if (cosLight <= 0.0)
        return 0.0;

    if (dot(incomingDirection, geometricNormal) * dot(outgoingDirection, geometricNormal) <= 0.0)
        return 0.0;

    float3 reflectance = Eval(material, position, shadingNormal, outgoingDirection, incomingDirection);
    if (all(reflectance == 0.0))
        return 0.0;

    float offsetSide = dot(incomingDirection, geometricNormal) >= 0.0 ? 1.0 : -1.0;
    if (IsOccluded(position + offsetSide * 1e-4 * geometricNormal, lightPoint.Position))
        return 0.0;

    float lightPdf = LightSolidAnglePdf(distanceSquared, cosLight, lightPoint.Area, params.LightCount);
    float materialPdf = Pdf(material, position, shadingNormal, outgoingDirection, incomingDirection);
    float3 emittedRadiance = EmittedRadiance(materials[lightPoint.MaterialId]);
    float cosSurface = max(0.0, dot(shadingNormal, incomingDirection));
    return PowerHeuristic(lightPdf, materialPdf) * emittedRadiance * reflectance * cosSurface / lightPdf;
}

float EmissionMisWeight(PreviousBounce previousBounce, float3 position, HitResult hit, float3 incomingRayDirection)
{
    if (!previousBounce.CompetesWithLightSampling())
        return 1.0;

    float3 toLight = position - previousBounce.Position;
    float cosLight = dot(hit.NormalExt, -incomingRayDirection);
    float lightArea = PrimitiveArea(hit.Primitive, hit.Index);
    float lightPdf = LightSolidAnglePdf(dot(toLight, toLight), cosLight, lightArea, params.LightCount);
    return PowerHeuristic(previousBounce.MaterialPdf, lightPdf);
}

static const uint MaxBounces = 64;

float3 Trace(Ray ray, inout Rng rng)
{
    float3 light = 0.0;
    float3 weight = 1.0;

    PreviousBounce previousBounce = PreviousBounce.Camera();

    for (uint bounce = 0; bounce < MaxBounces; ++bounce)
    {
        PROFILE_RAY(bounce);
        HitResult bestHit = TraceBvh(ray, 1e30, false);

        if (!bestHit.IsHit())
        {
            PROFILE_ADD(SkyEscapes, 1);
            light += weight * Sky(ray.Direction);
            break;
        }

        Material material = materials[bestHit.MaterialId];
        float3 shadingNormal = params.SmoothShading != 0 ? bestHit.NormalInterp : bestHit.Normal;

        if (params.DisplayNormals != 0)
            return 0.5 * (shadingNormal + 1.0);

        float3 position = ray.Origin + bestHit.T * ray.Direction;
        float3 outgoingDirection = -ray.Direction;
        if (dot(bestHit.NormalExt, outgoingDirection) > 0.0)
        {
            float3 emittedRadiance = EmittedRadiance(material);
            if (any(emittedRadiance > 0.0))
            {
                PROFILE_ADD(EmitterHits, 1);

                light += weight * EmissionMisWeight(previousBounce, position, bestHit, ray.Direction) * emittedRadiance;
            }
        }

        if (material.Type == MaterialType.Diffuse && all(material.Albedo.UnpackRgb() == 0.0))
        {
            PROFILE_ADD(Absorbed, 1);
            break;
        }

        if (!IsIdeal(material) && params.LightCount > 0)
            light += weight * EstimateDirectLight(material, position, shadingNormal, bestHit.NormalExt, outgoingDirection, rng);

        MaterialSample sample = Sample(material, position, shadingNormal, bestHit.NormalExt, outgoingDirection, rng);
        if (sample.Pdf <= 0.0 || all(sample.W == 0.0))
        {
            PROFILE_ADD(Absorbed, 1);
            break;
        }

        weight *= sample.W;
        previousBounce.Position = position;
        previousBounce.MaterialPdf = sample.IsIdeal != 0 ? 0.0 : sample.Pdf;

        if (all(weight == 0.0) || any(isnan(weight)) || any(isinf(weight)))
            break;

        if (bounce >= 3)
        {
            float continuationProbability = clamp(max(weight.r, max(weight.g, weight.b)), 0.05, 0.95);
            if (isnan(continuationProbability) || isinf(continuationProbability) || rng.Next() >= continuationProbability)
                break;
            weight /= continuationProbability;
        }

        float side = dot(sample.Wi, bestHit.NormalExt) >= 0.0 ? 1.0 : -1.0;
        ray.Origin = position + side * 1e-4 * bestHit.NormalExt;
        ray.Direction = sample.Wi;
    }
    return light;
}

void RenderPixel(uint2 pixel, uint2 frameSize)
{
    Rng rng = Rng(pixel, frameState.FrameIndex);
    Accumulator accum = Accumulator();

    uint cellsPerAxis = clamp((uint)floor(sqrt((float)params.SamplesPerPixel)), 1u, 8u);
    uint sampleCount = cellsPerAxis * cellsPerAxis;
    uint apertureCells[64];
    ShuffleCells(apertureCells, sampleCount, rng);

    for (uint sampleIndex = 0; sampleIndex < sampleCount; ++sampleIndex)
    {
        float2 pixelPoint = StratifiedPoint(sampleIndex, cellsPerAxis, rng);
        float2 aperturePoint = StratifiedPoint(apertureCells[sampleIndex], cellsPerAxis, rng);
        float3 C = Trace(BuildPrimaryRay(camera, pixel, frameSize, pixelPoint, aperturePoint), rng);
        PROFILE_ADD(Paths, 1);
        if (any(isnan(C)))
        {
            PROFILE_ADD(NanSamples, 1);
        }
        accum.Add(C);
    }

    pathTracerColor[pixel] = float4(accum.Average(), 1.0);
}

[shader("compute")]
[numthreads(8, 8, 1)]
void main(uint3 dispatchThreadId : SV_DispatchThreadID, uint groupIndex : SV_GroupIndex)
{
    uint2 frameSize;
    pathTracerColor.GetDimensions(frameSize.x, frameSize.y);

    uint2 pixel = dispatchThreadId.xy;
    ProfileBegin(groupIndex);
    if (all(pixel < frameSize))
        RenderPixel(pixel, frameSize);
    ProfileEnd(groupIndex);
}
