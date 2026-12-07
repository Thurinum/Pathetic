module Raycast;

import CPUType;
import Primitives;

[CPUType("RaycastParams")]
struct Params
{
    float3 Origin;
    float3 Direction;
    uint PlaneCount;
    uint SphereCount;
    uint TriangleCount;
}

[CPUType("RaycastHit")]
struct RaycastHit
{
    float T;
    PrimitiveType Primitive;
    uint Index;
    uint _Pad;
}

ConstantBuffer<Params> raycastParams;
StructuredBuffer<Plane> planes;
StructuredBuffer<Sphere> spheres;
StructuredBuffer<Triangle> triangles;
RWStructuredBuffer<RaycastHit> raycastHits;

[shader("compute")]
[numthreads(1, 1, 1)]
void main(uint3 dispatchThreadId : SV_DispatchThreadID)
{
    float3 origin = raycastParams.Origin;
    float3 direction = raycastParams.Direction;

    RaycastHit best;
    best.T = 1e30;
    best.Primitive = PrimitiveType.None;
    best.Index = 0;
    best._Pad = 0;

    for (uint i = 0; i < raycastParams.PlaneCount; ++i)
    {
        HitResult hit = IntersectPlane(origin, direction, planes[i], 1e-4, best.T);
        if (hit.IsHit())
        {
            best.T = hit.T;
            best.Primitive = PrimitiveType.Plane;
            best.Index = i;
        }
    }

    for (uint i = 0; i < raycastParams.SphereCount; ++i)
    {
        Sphere sphere = spheres[i];
        HitResult hit = IntersectSphere(origin, direction, sphere, 1e-4, best.T);
        if (hit.IsHit())
        {
            best.T = hit.T;
            best.Primitive = PrimitiveType.Sphere;
            best.Index = i;
        }
    }

    for (uint i = 0; i < raycastParams.TriangleCount; ++i)
    {
        HitResult hit = IntersectTriangle(origin, direction, triangles[i], 1e-4, best.T);
        if (hit.IsHit())
        {
            best.T = hit.T;
            best.Primitive = PrimitiveType.Triangle;
            best.Index = i;
        }
    }

    raycastHits[0] = best;
}
