using Pathetic.Renderer.Buffers;
using Pathetic.Renderer.Bvh;

namespace Pathetic.Renderer.Primitives;

[PrimitiveBaker(typeof(Gpu.Sphere))]
public sealed class SphereBaker(
    SparseSet<Gpu.Sphere> primitives,
    MaterialLibrary materials) : IPrimitiveBaker, IBvhPrimitiveSource, IPrimitiveHitResolver, IPrimitiveLightResolver
{
    private readonly Dictionary<PrimitiveInstanceId, Entry> _entries = [];

    private readonly record struct Entry(Handle Handle, PrimitiveInstance Instance);

    public Type PrimitiveType => typeof(Gpu.Sphere);
    public Gpu.PrimitiveType HitType => Gpu.PrimitiveType.Sphere;
    public uint Revision { get; private set; }

    public void Add(PrimitiveInstance instance)
    {
        Handle handle = primitives.Add(Build(instance));
        primitives.SetOwner(handle, instance.Owner);
        _entries.Add(instance.Id, new Entry(handle, instance));
        Revision++;
    }

    public void Update(PrimitiveInstance instance, PrimitiveChange changes)
    {
        if (!_entries.TryGetValue(instance.Id, out Entry entry))
            return;

        primitives.Update(entry.Handle, Build(instance));
        _entries[instance.Id] = entry with { Instance = instance };
        Revision++;
    }

    public void UpdateTransform(PrimitiveInstance instance)
    {
        if (!_entries.TryGetValue(instance.Id, out Entry entry))
            return;

        var sphere = (Gpu.Sphere)instance.Primitive;
        primitives.Update(entry.Handle, new Gpu.Sphere
        {
            Center = instance.Transform.Position,
            Radius = sphere.Radius,
            MaterialId = materials.GetOrAdd(entry.Instance.Material)
        });
        _entries[instance.Id] = entry with { Instance = instance };
        Revision++;
    }

    public void Remove(PrimitiveInstanceId id)
    {
        if (!_entries.Remove(id, out Entry entry))
            return;

        Handle handle = entry.Handle;
        primitives.Remove(ref handle);
        Revision++;
    }

    public void CollectPrimitives(List<BvhPrimitiveRef> output)
    {
        foreach (Entry entry in _entries.Values)
        {
            if (!primitives.TryGetDenseIndex(entry.Handle, out int denseIndex))
                continue;

            AxisAlignedBoundingBox bounds = entry.Instance.Primitive.GetBounds(entry.Instance.Transform);
            output.Add(new BvhPrimitiveRef(Gpu.PrimitiveType.Sphere, (uint)denseIndex, bounds));
        }
    }

    public bool TryResolveHit(uint index, out PrimitiveInstanceId id, out int part)
    {
        foreach ((PrimitiveInstanceId candidateId, Entry entry) in _entries)
        {
            if (primitives.TryGetDenseIndex(entry.Handle, out int denseIndex) && denseIndex == index)
            {
                id = candidateId;
                part = 0;
                return true;
            }
        }

        id = PrimitiveInstanceId.Invalid;
        part = 0;
        return false;
    }

    public bool TryGetSelectionRef(PrimitiveInstanceId id, int part, out uint index)
    {
        if (_entries.TryGetValue(id, out Entry entry) && primitives.TryGetDenseIndex(entry.Handle, out int denseIndex))
        {
            index = (uint)denseIndex;
            return true;
        }

        index = 0;
        return false;
    }

    public void CollectLightRefs(PrimitiveInstanceId id, List<Gpu.BvhPrimitiveRef> lights)
    {
        if (_entries.TryGetValue(id, out Entry entry) && primitives.TryGetDenseIndex(entry.Handle, out int denseIndex))
            lights.Add(new Gpu.BvhPrimitiveRef { Type = Gpu.PrimitiveType.Sphere, Index = (uint)denseIndex });
    }

    private Gpu.Sphere Build(PrimitiveInstance instance)
    {
        var sphere = (Gpu.Sphere)instance.Primitive;
        return new Gpu.Sphere
        {
            Center = instance.Transform.Position,
            Radius = sphere.Radius,
            MaterialId = materials.GetOrAdd(instance.Material)
        };
    }
}
