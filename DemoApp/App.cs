using DemoApp.Scenes;
using NeoVeldrid;
using Pathetic.SceneGraph.Scenes;

namespace DemoApp;

public sealed class App(
    SceneLoop loop,
    SceneManager sceneManager,
    SceneFactory sceneFactory)
{
    public void Run(Action<Scene, float, InputSnapshot>? drawUi = null)
    {
        Scene scene = sceneManager.CreateScene();

        if (drawUi is null)
            sceneFactory.Populate(scene, sceneFactory.Definitions[0]);

        loop.Run(scene, drawUi);
    }
}
