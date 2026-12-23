using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Renderer-neutral primitive instances owned by a scene. Consumers pull from this collection,
/// comparing <see cref="Version"/> to decide when to reconcile their own representation.
/// </summary>
public sealed class ScenePrimitives
{
    private readonly Dictionary<PrimitiveInstanceId, PrimitiveInstance> _instances = [];
    private ulong _nextId = 1;

    public uint Version { get; private set; }

    public IReadOnlyCollection<PrimitiveInstance> Instances => _instances.Values;

    public bool TryGet(PrimitiveInstanceId id, out PrimitiveInstance instance) =>
        _instances.TryGetValue(id, out instance);

    internal PrimitiveInstanceId Add(
        SceneObject owner,
        IPrimitive primitive,
        Gpu.Material material,
        PrimitiveTransform transform)
    {
        var id = new PrimitiveInstanceId(_nextId++);
        var instance = new PrimitiveInstance(id, owner, primitive, material, transform);
        _instances.Add(id, instance);
        Version++;
        return id;
    }

    internal void Update(
        PrimitiveInstanceId id,
        IPrimitive primitive,
        Gpu.Material material,
        PrimitiveTransform transform)
    {
        if (!_instances.TryGetValue(id, out PrimitiveInstance current))
            return;

        if (current.Primitive.Equals(primitive)
            && current.Material == material
            && current.Transform == transform)
            return;

        _instances[id] = current with
        {
            Primitive = primitive,
            Material = material,
            Transform = transform
        };
        Version++;
    }

    internal void Remove(PrimitiveInstanceId id)
    {
        if (_instances.Remove(id))
            Version++;
    }
}
