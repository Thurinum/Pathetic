using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Runtime/scene-renderer view. Holds the mapping from stable authoring primitive IDs to
/// renderer-side instances and exposes pick/selection resolution without duplicating it in
/// every baker.
/// </summary>
public sealed class RenderScene
{
    private readonly List<SceneObject?> _owners = [];
    private readonly List<Type?> _primitiveTypes = [];
    private readonly Dictionary<Gpu.PrimitiveType, List<IPrimitiveHitResolver>> _hitResolvers = [];
    private readonly Dictionary<Type, IPrimitiveHitResolver> _selectionResolvers = [];

    public void SetInstance(PrimitiveInstanceId id, SceneObject owner, Type primitiveType)
    {
        int index = IndexOf(id);
        EnsureCapacity(index);
        _owners[index] = owner;
        _primitiveTypes[index] = primitiveType;
    }

    public void RemoveInstance(PrimitiveInstanceId id)
    {
        int index = IndexOf(id);

        if (index >= _owners.Count)
            return;

        _owners[index] = null;
        _primitiveTypes[index] = null;
    }

    public void ClearInstances()
    {
        _owners.Clear();
        _primitiveTypes.Clear();
    }

    public bool TryGetPrimitiveType(PrimitiveInstanceId id, out Type primitiveType)
    {
        int index = IndexOf(id);

        if (index < _primitiveTypes.Count && _primitiveTypes[index] is { } type)
        {
            primitiveType = type;
            return true;
        }

        primitiveType = null!;
        return false;
    }

    public bool TryGetOwner(PrimitiveInstanceId id, out SceneObject owner)
    {
        int index = IndexOf(id);

        if (index < _owners.Count && _owners[index] is { } sceneObject)
        {
            owner = sceneObject;
            return true;
        }

        owner = null!;
        return false;
    }

    public IReadOnlyList<PrimitiveInstanceId> GetInstanceIds()
    {
        List<PrimitiveInstanceId> ids = [];

        for (int i = 0; i < _owners.Count; i++)
        {
            if (_owners[i] is not null)
                ids.Add(new PrimitiveInstanceId((ulong)(i + 1)));
        }

        return ids;
    }

    public void RegisterBaker(IPrimitiveBaker baker)
    {
        if (baker is not IPrimitiveHitResolver resolver)
            return;

        if (!_hitResolvers.TryGetValue(resolver.HitType, out List<IPrimitiveHitResolver>? resolvers))
        {
            resolvers = [];
            _hitResolvers.Add(resolver.HitType, resolvers);
        }

        resolvers.Add(resolver);
        _selectionResolvers[baker.PrimitiveType] = resolver;
    }

    public bool TryResolveHit(
        Gpu.PrimitiveType type,
        uint index,
        out PrimitiveInstanceId id,
        out int part,
        out SceneObject? owner)
    {
        id = PrimitiveInstanceId.Invalid;
        part = 0;
        owner = null;

        if (!_hitResolvers.TryGetValue(type, out List<IPrimitiveHitResolver>? resolvers))
            return false;

        foreach (IPrimitiveHitResolver resolver in resolvers)
        {
            if (!resolver.TryResolveHit(index, out id, out part))
                continue;

            if (TryGetOwner(id, out SceneObject instanceOwner))
                owner = instanceOwner;

            return true;
        }

        return false;
    }

    public bool TryGetSelectionRef(
        PrimitiveInstanceId id,
        int part,
        out Gpu.PrimitiveType type,
        out uint index)
    {
        type = Gpu.PrimitiveType.None;
        index = 0;

        if (!TryGetPrimitiveType(id, out Type primitiveType)
            || !_selectionResolvers.TryGetValue(primitiveType, out IPrimitiveHitResolver? resolver))
            return false;

        type = resolver.HitType;
        return resolver.TryGetSelectionRef(id, part, out index);
    }

    private void EnsureCapacity(int index)
    {
        while (_owners.Count <= index)
        {
            _owners.Add(null);
            _primitiveTypes.Add(null);
        }
    }

    private static int IndexOf(PrimitiveInstanceId id) => checked((int)(id.Value - 1));
}
