using System.Runtime.CompilerServices;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Renderer.Primitives;

public sealed class ScenePrimitiveStore
{
    private readonly ConditionalWeakTable<Scene, ScenePrimitives> _scenes = new();

    public ScenePrimitives Get(Scene scene) =>
        _scenes.GetValue(scene, static _ => new ScenePrimitives());
}
