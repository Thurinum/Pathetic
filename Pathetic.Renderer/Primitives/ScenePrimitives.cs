using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Authoring-side primitive store owned by a scene. Components write semantic changes here;
/// the renderer pulls a coalesced delta at the start of its frame.
/// </summary>
public sealed class ScenePrimitives
{
    private readonly Dictionary<PrimitiveInstanceId, PrimitiveInstance> _instances = [];
    private readonly List<PrimitiveChange> _dirtyFlags = [];
    private readonly List<PrimitiveInstance?> _removedSnapshots = [];
    private readonly List<ulong> _dirtyIds = [];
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
        EnsureCapacity(id);
        MarkDirty(id, PrimitiveChange.Added);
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

        PrimitiveChange changes = PrimitiveChange.None;

        if (!current.Primitive.Equals(primitive))
            changes |= PrimitiveChange.Data;

        if (current.Material != material)
            changes |= PrimitiveChange.Material;

        if (current.Transform != transform)
            changes |= PrimitiveChange.Transform;

        if (changes == PrimitiveChange.None)
            return;

        _instances[id] = current with
        {
            Primitive = primitive,
            Material = material,
            Transform = transform
        };
        MarkDirty(id, changes);
        Version++;
    }

    internal void Remove(PrimitiveInstanceId id)
    {
        if (!_instances.Remove(id, out PrimitiveInstance previous))
            return;

        int index = IndexOf(id);
        PrimitiveChange flags = _dirtyFlags[index];

        // Added and removed before the renderer ever pulled it: no-op.
        if ((flags & PrimitiveChange.Added) != 0)
        {
            _dirtyFlags[index] = PrimitiveChange.None;
            _removedSnapshots[index] = null;
        }
        else
        {
            _removedSnapshots[index] = previous;

            if (flags == PrimitiveChange.None)
                _dirtyIds.Add(id.Value);

            _dirtyFlags[index] = flags | PrimitiveChange.Removed;
        }

        Version++;
    }

    internal SceneDelta PullDelta()
    {
        if (_dirtyIds.Count == 0)
            return SceneDelta.Empty;

        List<PrimitiveUpdate> changes = new(_dirtyIds.Count);

        foreach (ulong value in _dirtyIds)
        {
            int index = checked((int)(value - 1));
            PrimitiveChange flags = _dirtyFlags[index];

            if (flags == PrimitiveChange.None)
                continue;

            var id = new PrimitiveInstanceId(value);
            PrimitiveInstance? instance = (flags & PrimitiveChange.Removed) != 0
                ? _removedSnapshots[index]
                : _instances.GetValueOrDefault(id);

            if (instance is { } snapshot)
                changes.Add(new PrimitiveUpdate(id, flags, snapshot));

            _dirtyFlags[index] = PrimitiveChange.None;
            _removedSnapshots[index] = null;
        }

        _dirtyIds.Clear();
        return changes.Count == 0 ? SceneDelta.Empty : new SceneDelta(changes);
    }

    private void MarkDirty(PrimitiveInstanceId id, PrimitiveChange changes)
    {
        int index = IndexOf(id);
        PrimitiveChange previous = _dirtyFlags[index];

        if (previous == PrimitiveChange.None)
            _dirtyIds.Add(id.Value);

        _dirtyFlags[index] = previous | changes;
    }

    private void EnsureCapacity(PrimitiveInstanceId id)
    {
        int required = checked((int)id.Value);

        while (_dirtyFlags.Count < required)
        {
            _dirtyFlags.Add(PrimitiveChange.None);
            _removedSnapshots.Add(null);
        }
    }

    private static int IndexOf(PrimitiveInstanceId id) => checked((int)(id.Value - 1));
}
