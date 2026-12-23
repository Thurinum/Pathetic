using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pathetic.Renderer.Bvh;
using Pathetic.Renderer.Lighting;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Pulls the scene's primitive instances and reconciles them with the active renderer's
/// hand-written primitive adapters.
/// </summary>
public sealed class PrimitiveSync(
    IServiceProvider provider,
    IEnumerable<RendererPrimitiveAdapters> registrations,
    IOptions<RendererOptions> options,
    SceneBvh sceneBvh,
    ScenePrimitiveStore store)
{
    private Dictionary<Type, IPrimitiveAdapter>? _adapters;
    private readonly Dictionary<Gpu.PrimitiveType, List<IPrimitiveHitResolver>> _hitResolvers = [];
    private Dictionary<PrimitiveInstanceId, PrimitiveInstance> _synced = [];
    private uint _syncedVersion;
    private LightList _lights = new(0, []);

    public void Sync(Scene scene)
    {
        ScenePrimitives primitives = store.Get(scene);

        if (_adapters is not null && primitives.Version == _syncedVersion)
            return;

        Dictionary<Type, IPrimitiveAdapter> adapters = _adapters ??= CreateAdapters();
        IReadOnlyCollection<PrimitiveInstance> instances = primitives.Instances;
        Dictionary<PrimitiveInstanceId, PrimitiveInstance> current = new(instances.Count);

        foreach (PrimitiveInstance instance in instances)
            current.Add(instance.Id, instance);

        foreach ((PrimitiveInstanceId id, PrimitiveInstance previous) in _synced)
        {
            if (!current.ContainsKey(id))
                GetAdapter(adapters, previous.Primitive).Remove(id);
        }

        foreach (PrimitiveInstance instance in current.Values)
        {
            if (!_synced.TryGetValue(instance.Id, out PrimitiveInstance previous))
            {
                GetAdapter(adapters, instance.Primitive).Add(instance);
                continue;
            }

            if (previous.Primitive.GetType() != instance.Primitive.GetType())
            {
                GetAdapter(adapters, previous.Primitive).Remove(instance.Id);
                GetAdapter(adapters, instance.Primitive).Add(instance);
                continue;
            }

            if (!previous.Primitive.Equals(instance.Primitive)
                || previous.Material != instance.Material
                || previous.Transform != instance.Transform)
            {
                GetAdapter(adapters, instance.Primitive).Update(instance);
            }
        }

        _synced = current;
        _syncedVersion = primitives.Version;
        RebuildLights(adapters);
    }

    public LightList GetLights() => _lights;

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

        if (_adapters is null || !_hitResolvers.TryGetValue(type, out List<IPrimitiveHitResolver>? resolvers))
            return false;

        foreach (IPrimitiveHitResolver resolver in resolvers)
        {
            if (!resolver.TryResolveHit(index, out id, out part))
                continue;

            if (_synced.TryGetValue(id, out PrimitiveInstance instance))
                owner = instance.Owner;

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

        if (_adapters is null
            || !_synced.TryGetValue(id, out PrimitiveInstance instance)
            || !_adapters.TryGetValue(instance.Primitive.GetType(), out IPrimitiveAdapter? adapter)
            || adapter is not IPrimitiveHitResolver resolver)
            return false;

        type = resolver.HitType;
        return resolver.TryGetSelectionRef(id, part, out index);
    }

    private Dictionary<Type, IPrimitiveAdapter> CreateAdapters()
    {
        string activeRenderer = options.Value.ActiveRenderer;
        RendererPrimitiveAdapters registration = registrations.FirstOrDefault(
            candidate => string.Equals(candidate.RendererName, activeRenderer, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"Renderer '{activeRenderer}' did not provide primitive bindings.");

        Dictionary<Type, Type> adapterTypes = DiscoverAdapterTypes(registration);
        Dictionary<Type, IPrimitiveAdapter> adapters = [];

        foreach ((Type primitiveType, Type adapterType) in adapterTypes)
        {
            var adapter = (IPrimitiveAdapter)ActivatorUtilities.CreateInstance(provider, adapterType);
            adapters.Add(primitiveType, adapter);

            if (adapter is IBvhPrimitiveSource bvhSource)
                sceneBvh.AddSource(bvhSource);

            if (adapter is IPrimitiveHitResolver hitResolver)
            {
                if (!_hitResolvers.TryGetValue(hitResolver.HitType, out List<IPrimitiveHitResolver>? resolvers))
                {
                    resolvers = [];
                    _hitResolvers.Add(hitResolver.HitType, resolvers);
                }

                resolvers.Add(hitResolver);
            }
        }

        return adapters;
    }

    private static Dictionary<Type, Type> DiscoverAdapterTypes(RendererPrimitiveAdapters registration)
    {
        HashSet<Type> boundTypes = [.. registration.Bindings.Select(binding => binding.PrimitiveType)];
        HashSet<Assembly> assemblies = [typeof(PrimitiveSync).Assembly, registration.RendererAssembly];
        Dictionary<Type, Type> adapterTypes = [];

        foreach (Assembly assembly in assemblies)
        {
            foreach (Type type in assembly.GetTypes())
            {
                if (type.IsAbstract || type.IsInterface || !typeof(IPrimitiveAdapter).IsAssignableFrom(type))
                    continue;

                PrimitiveAdapterAttribute? attribute = type.GetCustomAttribute<PrimitiveAdapterAttribute>();

                if (attribute is null)
                    continue;

                bool supported = boundTypes.Contains(attribute.PrimitiveType)
                    || (attribute.PrimitiveType == typeof(MeshPrimitive) && boundTypes.Contains(typeof(Gpu.Triangle)));

                if (supported)
                    adapterTypes[attribute.PrimitiveType] = type;
            }
        }

        return adapterTypes;
    }

    private void RebuildLights(Dictionary<Type, IPrimitiveAdapter> adapters)
    {
        List<Gpu.BvhPrimitiveRef> items = [];

        foreach (PrimitiveInstance instance in _synced.Values)
        {
            if (!instance.Material.IsEmissive)
                continue;

            if (adapters.TryGetValue(instance.Primitive.GetType(), out IPrimitiveAdapter? adapter)
                && adapter is IPrimitiveLightResolver lightResolver)
            {
                lightResolver.CollectLightRefs(instance.Id, items);
            }
        }

        if (!items.SequenceEqual(_lights.Items))
            _lights = new LightList(_lights.Version + 1, [.. items]);
    }

    private static IPrimitiveAdapter GetAdapter(
        Dictionary<Type, IPrimitiveAdapter> adapters,
        IPrimitive primitive)
    {
        Type type = primitive.GetType();

        if (adapters.TryGetValue(type, out IPrimitiveAdapter? adapter))
            return adapter;

        string supported = string.Join(", ", adapters.Keys.Select(key => key.Name));
        throw new InvalidOperationException(
            $"The active renderer has no adapter for primitive '{type.Name}'. Supported primitives: {supported}.");
    }
}
