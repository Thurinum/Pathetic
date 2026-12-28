using Pathetic.Renderer.Assets;
using Pathetic.SceneGraph.Scenes;

namespace DemoApp.Scenes;

public sealed class SceneFactory(SceneManager sceneManager, ObjLoader objLoader, IEnumerable<ISceneDefinition> definitions)
{
    public IReadOnlyList<ISceneDefinition> Definitions { get; } = [.. definitions];

    public IReadOnlyList<SceneObject> Populate(Scene scene, ISceneDefinition definition)
    {
        var builder = new SceneBuilder(sceneManager, scene, objLoader);
        definition.Build(builder);
        builder.AddCamera(definition.Camera);

        return builder.Created;
    }
}
