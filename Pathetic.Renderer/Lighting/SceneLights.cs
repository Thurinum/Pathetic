using Pathetic.Renderer.Buffers;

namespace Pathetic.Renderer.Lighting;

public readonly record struct LightList(uint Version, Gpu.BvhPrimitiveRef[] Items);

public sealed class SceneLights(
    StructuredBuffer<Gpu.Sphere> spheres,
    StructuredBuffer<Gpu.Plane> planes,
    StructuredBuffer<Gpu.Triangle> triangles,
    StructuredBuffer<Gpu.Material> materials)
{
    private uint _sphereRevision = uint.MaxValue;
    private uint _planeRevision = uint.MaxValue;
    private uint _triangleRevision = uint.MaxValue;
    private uint _materialRevision = uint.MaxValue;
    private Gpu.BvhPrimitiveRef[] _sphereLights = [];
    private Gpu.BvhPrimitiveRef[] _planeLights = [];
    private Gpu.BvhPrimitiveRef[] _triangleLights = [];

    private LightList _current = new(0, []);

    public LightList GetLights()
    {
        if (IsStale)
            Rebuild();

        return _current;
    }

    private bool IsStale =>
        _sphereRevision != spheres.Revision
        || _planeRevision != planes.Revision
        || _triangleRevision != triangles.Revision
        || _materialRevision != materials.Revision;

    private void Rebuild()
    {
        bool materialsChanged = _materialRevision != materials.Revision;
        if (materialsChanged || _sphereRevision != spheres.Revision)
            _sphereLights = FindEmissive(Gpu.PrimitiveType.Sphere, spheres.Values, sphere => sphere.MaterialId);
        if (materialsChanged || _planeRevision != planes.Revision)
            _planeLights = FindEmissive(Gpu.PrimitiveType.Plane, planes.Values, plane => plane.MaterialId);
        if (materialsChanged || _triangleRevision != triangles.Revision)
            _triangleLights = FindEmissive(Gpu.PrimitiveType.Triangle, triangles.Values, triangle => triangle.MaterialId);

        _sphereRevision = spheres.Revision;
        _planeRevision = planes.Revision;
        _triangleRevision = triangles.Revision;
        _materialRevision = materials.Revision;

        Gpu.BvhPrimitiveRef[] lights = [.. _sphereLights, .. _planeLights, .. _triangleLights];
        if (!lights.SequenceEqual(_current.Items))
            _current = new LightList(_current.Version + 1, lights);
    }

    private Gpu.BvhPrimitiveRef[] FindEmissive<TPrimitive>(
        Gpu.PrimitiveType type,
        ReadOnlySpan<TPrimitive> primitives,
        Func<TPrimitive, uint> materialIdOf)
    {
        List<Gpu.BvhPrimitiveRef> lights = [];
        for (uint index = 0; index < primitives.Length; index++)
        {
            ref readonly Gpu.Material material = ref materials.Values[(int)materialIdOf(primitives[(int)index])];
            bool emitsColor = (material.Emission.R | material.Emission.G | material.Emission.B) != 0;
            if (material.EmissionStrength > 0 && emitsColor)
                lights.Add(new Gpu.BvhPrimitiveRef { Type = type, Index = index });
        }

        return lights.ToArray();
    }
}
