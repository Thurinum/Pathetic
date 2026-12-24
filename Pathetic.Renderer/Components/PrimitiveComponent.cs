using Pathetic.Renderer.Primitives;
using Pathetic.SceneGraph;
using Pathetic.SceneGraph.Components;

namespace Pathetic.Renderer.Components;

/// <summary>
/// Adds a shared primitive to the scene. Renderers discover it by pulling from the scene's
/// <see cref="ScenePrimitives"/> collection.
/// </summary>
public sealed class PrimitiveComponent(ScenePrimitiveStore store) : Component
{
    private ScenePrimitives? _primitives;
    private PrimitiveInstanceId _id = PrimitiveInstanceId.Invalid;

    public IPrimitive? Primitive { get; set; }
    public Gpu.Material Material { get; set; } = Gpu.Material.Default;

    protected override void Setup()
    {
        IPrimitive primitive = Primitive
            ?? throw new InvalidOperationException($"{nameof(PrimitiveComponent)} on '{Parent.Name}' requires a primitive.");

        _primitives = store.Get(Root);
        _id = _primitives.Add(Parent, primitive, Material, CaptureTransform());
    }

    protected override void LateUpdate(float deltaTime)
    {
        if (_primitives is null || !_id.IsValid || Primitive is null)
            return;

        _primitives.Update(_id, Primitive, Material, CaptureTransform());
    }

    protected override void Cleanup()
    {
        if (_primitives is null || !_id.IsValid)
            return;

        _primitives.Remove(_id);
        _id = PrimitiveInstanceId.Invalid;
    }

    private PrimitiveTransform CaptureTransform()
    {
        Transform transform = Parent.Transform;
        return new PrimitiveTransform(transform.Position, transform.Rotation, transform.Scale);
    }
}
