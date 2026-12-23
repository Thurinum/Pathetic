module BlinnPhong;

import CPUType;
import Primitives;
import Materials;
import Camera;
import Environment;
import FrameState;
import Bvh;

[CPUType("BlinnPhongParams")]
struct Params
{
    uint PlaneCount;
    uint SphereCount;
    uint TriangleCount;
    uint BvhNodeCount;
    uint DisplayNormals;
    uint SmoothShading;
    uint LightCount;
    uint _Pad;
}

struct BvhStackEntry
{
    uint Node;
    float Near;
};

struct LightSource
{
    float3 Position;
    float3 Normal;
    float3 Radiance;
    float Area;
};

RWTexture2D<float4> hdrColor;
ConstantBuffer<Camera> camera;
StructuredBuffer<Plane> planes;
StructuredBuffer<Sphere> spheres;
StructuredBuffer<Triangle> triangles;
StructuredBuffer<Material> materials;
ConstantBuffer<Params> params;
StructuredBuffer<BvhNode> bvhNodes;
StructuredBuffer<BvhPrimitiveRef> bvhPrimitiveRefs;
StructuredBuffer<BvhPrimitiveRef> lights;

HitResult TraceBvh(Ray ray, float maxDistance, bool anyHit)
{
    if (params.BvhNodeCount == 0)
        return HitResult.Miss();

    HitResult bestHit = HitResult.Miss();
    float bestT = maxDistance;

    BvhIntersection rootIntersection = bvhNodes[BvhNode.Root].Intersects(ray, 1e-4, bestT);
    if (!rootIntersection.Hit)
        return bestHit;

    BvhStackEntry stack[64];
    uint stackSize = 0;
    stack[stackSize++] = { BvhNode.Root, rootIntersection.Near };

    while (stackSize > 0)
    {
        BvhStackEntry entry = stack[--stackSize];
        if (entry.Near > bestT)
            continue;

        BvhNode node = bvhNodes[entry.Node];
        if (node.PrimitiveCount > 0)
        {
            for (uint i = 0; i < node.PrimitiveCount; ++i)
            {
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
            bool leftIsNearer = leftIntersection.Near < rightIntersection.Near;
            stack[stackSize++] = { leftIsNearer ? node.Right : node.Left, leftIsNearer ? rightIntersection.Near : leftIntersection.Near };
            stack[stackSize++] = { leftIsNearer ? node.Left : node.Right, leftIsNearer ? leftIntersection.Near : rightIntersection.Near };
        }
    }

    return bestHit;
}

bool IsOccluded(float3 origin, float3 target)
{
    float3 toTarget = target - origin;
    float distance = length(toTarget);
    Ray ray = { origin, toTarget / distance };
    return TraceBvh(ray, distance - 1e-3, true).IsHit();
}

LightSource GetLight(BvhPrimitiveRef lightRef, float3 fromPosition)
{
    LightSource light;
    light.Position = 0.0;
    light.Normal = float3(0.0, 1.0, 0.0);
    light.Radiance = 0.0;
    light.Area = 0.0;

    if (lightRef.Type == PrimitiveType.Sphere)
    {
        Sphere sphere = spheres[lightRef.Index];
        float3 toReceiver = normalize(fromPosition - sphere.Center);
        light.Position = sphere.Center + sphere.Radius * toReceiver;
        light.Normal = toReceiver;
        light.Area = 4.0 * float.getPi() * sphere.Radius * sphere.Radius;
        Material material = materials[sphere.MaterialId];
        light.Radiance = material.Emission.UnpackRgb() * material.EmissionStrength;
    }
    else if (lightRef.Type == PrimitiveType.Plane)
    {
        Plane plane = planes[lightRef.Index];
        light.Position = plane.Center;
        light.Normal = normalize(cross(plane.U, plane.V));
        if (dot(light.Normal, fromPosition - plane.Center) < 0.0)
            light.Normal = -light.Normal;
        light.Area = 4.0 * length(cross(plane.U, plane.V));
        Material material = materials[plane.MaterialId];
        light.Radiance = material.Emission.UnpackRgb() * material.EmissionStrength;
    }
    else if (lightRef.Type == PrimitiveType.Triangle)
    {
        Triangle triangle = triangles[lightRef.Index];
        SurfaceSample sample = triangle.Sample(float2(0.5, 0.5));
        light.Position = sample.Position;
        light.Normal = sample.Normal;
        if (dot(light.Normal, fromPosition - sample.Position) < 0.0)
            light.Normal = -light.Normal;
        light.Area = sample.Area;
        Material material = materials[sample.MaterialId];
        light.Radiance = material.Emission.UnpackRgb() * material.EmissionStrength;
    }

    return light;
}

float3 ShadeBlinnPhong(HitResult hit, Ray ray)
{
    Material material = materials[hit.MaterialId];
    float3 shadingNormal = params.SmoothShading != 0 ? hit.NormalInterp : hit.Normal;

    if (params.DisplayNormals != 0)
        return 0.5 * (shadingNormal + 1.0);

    float3 position = ray.Origin + hit.T * ray.Direction;
    float3 view = -ray.Direction;
    float3 n = shadingNormal;
    float3 albedo = material.Albedo.UnpackRgb();
    float3 emission = material.Emission.UnpackRgb() * material.EmissionStrength;

    if (dot(hit.NormalExt, view) > 0.0 && any(emission > 0.0))
        return emission;

    float3 specularColor = material.NormalIncidenceReflectance.UnpackRgb();
    if (all(specularColor == 0.0))
        specularColor = float3(0.04);

    float shininess = lerp(8.0, 256.0, saturate(1.0 - material.Roughness));
    float3 color = albedo * 0.02;

    for (uint i = 0; i < params.LightCount; ++i)
    {
        LightSource light = GetLight(lights[i], position);
        if (light.Area <= 0.0)
            continue;

        float3 toLight = light.Position - position;
        float distanceSquared = dot(toLight, toLight);
        if (distanceSquared <= 1e-8)
            continue;

        float distance = sqrt(distanceSquared);
        float3 incoming = toLight / distance;
        float cosSurface = max(dot(n, incoming), 0.0);
        if (cosSurface <= 0.0)
            continue;

        float cosLight = max(dot(light.Normal, -incoming), 0.0);
        if (cosLight <= 0.0)
            continue;

        float offsetSide = dot(incoming, hit.NormalExt) >= 0.0 ? 1.0 : -1.0;
        if (IsOccluded(position + offsetSide * 1e-4 * hit.NormalExt, light.Position))
            continue;

        float3 halfVector = normalize(incoming + view);
        float cosHalf = max(dot(n, halfVector), 0.0);
        float3 diffuse = albedo / float.getPi();
        float3 specular = specularColor * pow(cosHalf, shininess);

        float attenuation = light.Area * cosLight / max(distanceSquared, 1e-4);
        color += light.Radiance * (diffuse + specular) * cosSurface * attenuation;
    }

    return color;
}

void RenderPixel(uint2 pixel, uint2 frameSize)
{
    float2 screen = (float2(pixel) + 0.5) / float2(frameSize);
    Ray ray;
    ray.Origin = camera.Origin;
    ray.Direction = normalize(BuildViewPlaneDirection(camera, screen, frameSize));

    HitResult hit = TraceBvh(ray, 1e30, false);
    float3 color = hit.IsHit() ? ShadeBlinnPhong(hit, ray) : Sky(ray.Direction);
    hdrColor[pixel] = float4(color, 1.0);
}

[shader("compute")]
[numthreads(8, 8, 1)]
void main(uint3 dispatchThreadId : SV_DispatchThreadID)
{
    uint2 frameSize;
    hdrColor.GetDimensions(frameSize.x, frameSize.y);
    uint2 pixel = dispatchThreadId.xy;
    if (any(pixel >= frameSize))
        return;

    RenderPixel(pixel, frameSize);
}
