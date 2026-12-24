using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pathetic.Renderer.Bvh;
using Pathetic.Renderer.Lighting;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Renderer.Primitives;

/// <summary>
/// Consumes the authoring scene's coalesced delta and dispatches it to the active renderer's
/// primitive bakers, updating the runtime render scene.
/// </summary>
public sealed class RenderSceneBuilder(
    IServiceProvider provider,
    IEnumerable<RendererPrimitiveBindings> registrations,
    IOptions<RendererOptions> options,
    SceneBvh sceneBvh,
    ScenePrimitiveStore store,
    RenderScene renderScene)
{
    private Dictionary<Type, IPrimitiveBaker>? _bakers;
    private ScenePrimitives? _activeScene;
    private readonly HashSet<PrimitiveInstanceId> _emissive = [];
    private LightList _lights = new(0, []);

    public void Apply(Scene scene)
    {
        ScenePrimitives primitives = store.Get(scene);

        if (!ReferenceEquals(_activeScene, primitives))
        {
            ResetForNewScene(primitives);
        }

        Dictionary<Type, IPrimitiveBaker> bakers = _bakers ??= CreateBakers();
        SceneDelta delta = primitives.PullDelta();

        if (delta.IsEmpty)
            return;

        bool lightsDirty = false;

        foreach (PrimitiveUpdate update in delta.Changes)
        {
            PrimitiveInstanceId id = update.Id;
            PrimitiveInstance instance = update.Instance;
            PrimitiveChange change = update.Change;

            if (change.HasFlag(PrimitiveChange.Added))
            {
                GetBaker(bakers, instance.Primitive).Add(instance);
                renderScene.SetInstance(id, instance.Owner, instance.Primitive.GetType());
                UpdateEmissive(id, instance, transformChanged: false, ref lightsDirty);
                continue;
            }

            if (change.HasFlag(PrimitiveChange.Removed))
            {
                Type previousType = instance.Primitive.GetType();

                if (bakers.TryGetValue(previousType, out IPrimitiveBaker? previousBaker))
                    previousBaker.Remove(id);

                renderScene.RemoveInstance(id);

                if (_emissive.Remove(id))
                    lightsDirty = true;

                continue;
            }

            Type currentType = instance.Primitive.GetType();
            bool typeChanged = renderScene.TryGetPrimitiveType(id, out Type existingType)
                && existingType != currentType;

            if (typeChanged)
            {
                if (bakers.TryGetValue(existingType, out IPrimitiveBaker? previousBaker))
                    previousBaker.Remove(id);

                GetBaker(bakers, instance.Primitive).Add(instance);
                renderScene.SetInstance(id, instance.Owner, currentType);
                UpdateEmissive(id, instance, transformChanged: false, ref lightsDirty);
                continue;
            }

            PrimitiveChange payloadChange = change & (PrimitiveChange.Transform | PrimitiveChange.Material | PrimitiveChange.Data);

            if (payloadChange == PrimitiveChange.Transform)
                GetBaker(bakers, instance.Primitive).UpdateTransform(instance);
            else
                GetBaker(bakers, instance.Primitive).Update(instance, change);

            renderScene.SetInstance(id, instance.Owner, currentType);
            UpdateEmissive(id, instance, transformChanged: payloadChange == PrimitiveChange.Transform, ref lightsDirty);
        }

        if (lightsDirty)
            RebuildLights(bakers);
    }

    public LightList GetLights() => _lights;

    private void ResetForNewScene(ScenePrimitives primitives)
    {
        if (_activeScene is not null && _bakers is not null)
        {
            foreach (PrimitiveInstanceId id in renderScene.GetInstanceIds())
            {
                if (renderScene.TryGetPrimitiveType(id, out Type type)
                    && _bakers.TryGetValue(type, out IPrimitiveBaker? baker))
                {
                    baker.Remove(id);
                }
            }
        }

        renderScene.ClearInstances();
        _emissive.Clear();

        if (_lights.Items.Length > 0)
            _lights = new LightList(_lights.Version + 1, []);

        _activeScene = primitives;
    }

    private Dictionary<Type, IPrimitiveBaker> CreateBakers()
    {
        string activeRenderer = options.Value.ActiveRenderer;
        RendererPrimitiveBindings registration = registrations.FirstOrDefault(
            candidate => string.Equals(candidate.RendererName, activeRenderer, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"Renderer '{activeRenderer}' did not provide primitive bindings.");

        Dictionary<Type, Type> bakerTypes = DiscoverBakerTypes(registration);
        Dictionary<Type, IPrimitiveBaker> bakers = [];

        foreach ((Type primitiveType, Type bakerType) in bakerTypes)
        {
            var baker = (IPrimitiveBaker)ActivatorUtilities.CreateInstance(provider, bakerType);
            bakers.Add(primitiveType, baker);
            renderScene.RegisterBaker(baker);

            if (baker is IBvhPrimitiveSource bvhSource)
                sceneBvh.AddSource(bvhSource);
        }

        return bakers;
    }

    private static Dictionary<Type, Type> DiscoverBakerTypes(RendererPrimitiveBindings registration)
    {
        HashSet<Type> boundTypes = [.. registration.Bindings.Select(binding => binding.PrimitiveType)];
        HashSet<Assembly> assemblies = [typeof(RenderSceneBuilder).Assembly, registration.RendererAssembly];
        Dictionary<Type, Type> bakerTypes = [];

        foreach (Assembly assembly in assemblies)
        {
            foreach (Type type in assembly.GetTypes())
            {
                if (type.IsAbstract || type.IsInterface || !typeof(IPrimitiveBaker).IsAssignableFrom(type))
                    continue;

                PrimitiveBakerAttribute? attribute = type.GetCustomAttribute<PrimitiveBakerAttribute>();

                if (attribute is null)
                    continue;

                bool supported = boundTypes.Contains(attribute.PrimitiveType)
                    || (attribute.PrimitiveType == typeof(MeshPrimitive) && boundTypes.Contains(typeof(Gpu.Triangle)));

                if (supported)
                    bakerTypes[attribute.PrimitiveType] = type;
            }
        }

        return bakerTypes;
    }

    private void UpdateEmissive(
        PrimitiveInstanceId id,
        PrimitiveInstance instance,
        bool transformChanged,
        ref bool lightsDirty)
    {
        bool wasEmissive = _emissive.Contains(id);
        bool isEmissive = instance.Material.IsEmissive;

        if (isEmissive)
        {
            _emissive.Add(id);

            if (!wasEmissive)
                lightsDirty = true;
        }
        else if (wasEmissive)
        {
            _emissive.Remove(id);
            lightsDirty = true;
        }

        if (transformChanged && wasEmissive && isEmissive)
            lightsDirty = true;
    }

    private void RebuildLights(Dictionary<Type, IPrimitiveBaker> bakers)
    {
        List<Gpu.BvhPrimitiveRef> items = [];

        foreach (PrimitiveInstanceId id in _emissive.OrderBy(static id => id.Value))
        {
            if (!renderScene.TryGetPrimitiveType(id, out Type type)
                || !bakers.TryGetValue(type, out IPrimitiveBaker? baker)
                || baker is not IPrimitiveLightResolver lightResolver)
                continue;

            lightResolver.CollectLightRefs(id, items);
        }

        if (!items.SequenceEqual(_lights.Items))
            _lights = new LightList(_lights.Version + 1, [.. items]);
    }

    private static IPrimitiveBaker GetBaker(
        Dictionary<Type, IPrimitiveBaker> bakers,
        IPrimitive primitive)
    {
        Type type = primitive.GetType();

        if (bakers.TryGetValue(type, out IPrimitiveBaker? baker))
            return baker;

        string supported = string.Join(", ", bakers.Keys.Select(key => key.Name));
        throw new InvalidOperationException(
            $"The active renderer has no baker for primitive '{type.Name}'. Supported primitives: {supported}.");
    }
}
