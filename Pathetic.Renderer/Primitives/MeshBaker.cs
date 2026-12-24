using Pathetic.Renderer.Buffers;
using Pathetic.Renderer.Bvh;
using Pathetic.Renderer.MeshTransforms;

namespace Pathetic.Renderer.Primitives;

[PrimitiveBaker(typeof(MeshPrimitive))]
public sealed class MeshBaker(
    SparseSet<Gpu.Triangle> triangles,
    MaterialLibrary materials,
    MeshTransformLibrary transforms) : IPrimitiveBaker, IBvhPrimitiveSource, IPrimitiveHitResolver, IPrimitiveLightResolver
{
    private sealed class MeshState
    {
        public required MeshAsset Asset { get; init; }
        public required PrimitiveInstance Instance { get; set; }
        public required List<Handle> Handles { get; init; }
        public required uint TransformId { get; init; }
        public required uint MaterialId { get; set; }
    }

    private readonly Dictionary<PrimitiveInstanceId, MeshState> _states = [];

    public Type PrimitiveType => typeof(MeshPrimitive);
    public Gpu.PrimitiveType HitType => Gpu.PrimitiveType.Triangle;
    public uint Revision { get; private set; }

    public void Add(PrimitiveInstance instance)
    {
        var mesh = (MeshPrimitive)instance.Primitive;
        MeshState state = CreateState(mesh.Asset, instance);
        _states.Add(instance.Id, state);
        Revision++;
    }

    public void Update(PrimitiveInstance instance, PrimitiveChange changes)
    {
        if (!_states.TryGetValue(instance.Id, out MeshState? state))
            return;

        var mesh = (MeshPrimitive)instance.Primitive;

        if (!ReferenceEquals(state.Asset, mesh.Asset))
        {
            RemoveState(state);
            _states[instance.Id] = CreateState(mesh.Asset, instance);
            Revision++;
            return;
        }

        state.Instance = instance;
        transforms.Update(state.TransformId, MeshTransformExtensions.FromMatrix(instance.Transform.ToMatrix()));

        uint materialId = materials.GetOrAdd(instance.Material);
        if (materialId != state.MaterialId)
        {
            for (int i = 0; i < state.Handles.Count; i++)
            {
                Handle handle = state.Handles[i];
                triangles.Update(handle, mesh.Asset.Triangles[i] with
                {
                    MaterialId = materialId,
                    TransformId = state.TransformId
                });
            }

            state.MaterialId = materialId;
        }

        Revision++;
    }

    public void UpdateTransform(PrimitiveInstance instance)
    {
        if (!_states.TryGetValue(instance.Id, out MeshState? state))
            return;

        state.Instance = instance;
        transforms.Update(state.TransformId, MeshTransformExtensions.FromMatrix(instance.Transform.ToMatrix()));
        Revision++;
    }

    public void Remove(PrimitiveInstanceId id)
    {
        if (!_states.Remove(id, out MeshState? state))
            return;

        RemoveState(state);
        Revision++;
    }

    public void CollectPrimitives(List<BvhPrimitiveRef> output)
    {
        foreach (MeshState state in _states.Values)
        {
            var mesh = (MeshPrimitive)state.Instance.Primitive;

            for (int i = 0; i < state.Handles.Count; i++)
            {
                if (!triangles.TryGetDenseIndex(state.Handles[i], out int denseIndex))
                    continue;

                AxisAlignedBoundingBox bounds = mesh.GetTriangleBounds(i, state.Instance.Transform);
                output.Add(new BvhPrimitiveRef(Gpu.PrimitiveType.Triangle, (uint)denseIndex, bounds));
            }
        }
    }

    public bool TryResolveHit(uint index, out PrimitiveInstanceId id, out int part)
    {
        foreach ((PrimitiveInstanceId candidateId, MeshState state) in _states)
        {
            for (int i = 0; i < state.Handles.Count; i++)
            {
                if (triangles.TryGetDenseIndex(state.Handles[i], out int denseIndex) && denseIndex == index)
                {
                    id = candidateId;
                    part = i;
                    return true;
                }
            }
        }

        id = PrimitiveInstanceId.Invalid;
        part = 0;
        return false;
    }

    public bool TryGetSelectionRef(PrimitiveInstanceId id, int part, out uint index)
    {
        if (_states.TryGetValue(id, out MeshState? state)
            && part >= 0
            && part < state.Handles.Count
            && triangles.TryGetDenseIndex(state.Handles[part], out int denseIndex))
        {
            index = (uint)denseIndex;
            return true;
        }

        index = 0;
        return false;
    }

    public void CollectLightRefs(PrimitiveInstanceId id, List<Gpu.BvhPrimitiveRef> lights)
    {
        if (!_states.TryGetValue(id, out MeshState? state))
            return;

        foreach (Handle handle in state.Handles)
        {
            if (triangles.TryGetDenseIndex(handle, out int denseIndex))
                lights.Add(new Gpu.BvhPrimitiveRef { Type = Gpu.PrimitiveType.Triangle, Index = (uint)denseIndex });
        }
    }

    private MeshState CreateState(MeshAsset asset, PrimitiveInstance instance)
    {
        uint transformId = transforms.Add(MeshTransformExtensions.FromMatrix(instance.Transform.ToMatrix()));
        uint materialId = materials.GetOrAdd(instance.Material);
        List<Handle> handles = new(asset.Triangles.Length);

        foreach (Gpu.Triangle triangle in asset.Triangles)
        {
            Handle handle = triangles.Add(triangle with
            {
                MaterialId = materialId,
                TransformId = transformId
            });
            triangles.SetOwner(handle, instance.Owner);
            handles.Add(handle);
        }

        return new MeshState
        {
            Asset = asset,
            Instance = instance,
            Handles = handles,
            TransformId = transformId,
            MaterialId = materialId
        };
    }

    private void RemoveState(MeshState state)
    {
        for (int i = state.Handles.Count - 1; i >= 0; i--)
        {
            Handle handle = state.Handles[i];
            triangles.Remove(ref handle);
        }

        transforms.Remove(state.TransformId);
    }
}
