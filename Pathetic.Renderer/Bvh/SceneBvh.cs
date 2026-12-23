using System.Numerics;
using Pathetic.Renderer.Buffers;

namespace Pathetic.Renderer.Bvh;

public sealed partial class SceneBvh(
    StructuredBuffer<Gpu.Sphere> spheres,
    StructuredBuffer<Gpu.Plane> planes,
    StructuredBuffer<Gpu.Triangle> triangles,
    StructuredBuffer<Gpu.MeshTransform> meshTransforms)
{
    private uint _sphereRevision;
    private uint _planeRevision;
    private uint _triangleRevision;
    private uint _transformRevision;

    public uint Version { get; private set; }
    public Gpu.BvhNode[] Nodes { get; private set; } = [];
    public Gpu.BvhPrimitiveRef[] PrimitiveRefs { get; private set; } = [];

    public bool IsDirty { get =>
        !field
        || _sphereRevision != spheres.Revision
        || _planeRevision != planes.Revision
        || _triangleRevision != triangles.Revision
        || _transformRevision != meshTransforms.Revision; private set;
    }

    [Profile]
    public void Rebuild()
    {
        List<BvhPrimitiveRef> references = [];
        AppendSpheres(references);
        AppendPlanes(references);
        AppendTriangles(references);

        List<Gpu.BvhNode> nodes = [];
        List<Gpu.BvhPrimitiveRef> primitiveRefs = [];

        if (references.Count > 0)
        {
            BvhNode root = BvhBuilder.Build(references);
            root.Flatten(nodes, primitiveRefs);
        }

        Nodes = nodes.ToArray();
        PrimitiveRefs = primitiveRefs.ToArray();
        _sphereRevision = spheres.Revision;
        _planeRevision = planes.Revision;
        _triangleRevision = triangles.Revision;
        _transformRevision = meshTransforms.Revision;
        IsDirty = true;
        Version++;
    }

    private void AppendSpheres(List<BvhPrimitiveRef> references)
    {
        ReadOnlySpan<Gpu.Sphere> source = spheres.Values;
        for (uint i = 0; i < source.Length; i++)
        {
            Gpu.Sphere sphere = source[(int)i];
            Vector3 radius = new(sphere.Radius);
            references.Add(new BvhPrimitiveRef(
                Gpu.PrimitiveType.Sphere,
                i,
                new AxisAlignedBoundingBox(sphere.Center - radius, sphere.Center + radius)));
        }
    }

    private void AppendPlanes(List<BvhPrimitiveRef> references)
    {
        ReadOnlySpan<Gpu.Plane> source = planes.Values;
        for (uint i = 0; i < source.Length; i++)
        {
            Gpu.Plane plane = source[(int)i];
            Vector3 p0 = plane.Center - plane.U - plane.V;
            Vector3 p1 = plane.Center + plane.U - plane.V;
            Vector3 p2 = plane.Center - plane.U + plane.V;
            Vector3 p3 = plane.Center + plane.U + plane.V;

            AxisAlignedBoundingBox bounds = AxisAlignedBoundingBox.Empty
                .Include(p0).Include(p1).Include(p2).Include(p3);

            references.Add(new BvhPrimitiveRef(Gpu.PrimitiveType.Plane, i, bounds));
        }
    }

    private void AppendTriangles(List<BvhPrimitiveRef> references)
    {
        ReadOnlySpan<Gpu.Triangle> source = triangles.Values;
        ReadOnlySpan<Gpu.MeshTransform> transforms = meshTransforms.Values;

        for (uint i = 0; i < source.Length; i++)
        {
            Gpu.Triangle triangle = source[(int)i];

            AxisAlignedBoundingBox bounds = AxisAlignedBoundingBox.Empty
                .Include(triangle.V0).Include(triangle.V1).Include(triangle.V2);

            if (triangle.TransformId < transforms.Length)
                bounds = TransformBounds(bounds, transforms[(int)triangle.TransformId]);

            references.Add(new BvhPrimitiveRef(Gpu.PrimitiveType.Triangle, i, bounds));
        }
    }

    private static AxisAlignedBoundingBox TransformBounds(AxisAlignedBoundingBox bounds, Gpu.MeshTransform transform)
    {
        AxisAlignedBoundingBox result = AxisAlignedBoundingBox.Empty;

        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 point = new(
                (corner & 1) == 0 ? bounds.Min.X : bounds.Max.X,
                (corner & 2) == 0 ? bounds.Min.Y : bounds.Max.Y,
                (corner & 4) == 0 ? bounds.Min.Z : bounds.Max.Z);

            Vector3 transformed = point.X * transform.ForwardX
                + point.Y * transform.ForwardY
                + point.Z * transform.ForwardZ
                + transform.ForwardOffset;
            result = result.Include(transformed);
        }

        return result;
    }
}
