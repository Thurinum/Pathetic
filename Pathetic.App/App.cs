using Pathetic.App.Components.GUI;
using Pathetic.SceneGraph.Editor;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.App;

public sealed class App(
    SceneLoop loop,
    SceneManager sceneManager)
{
    public void Run()
    {
        var scene = sceneManager.CreateScene();

        sceneManager.CreateObject(scene, "topBar")
            .AddComponent<TopBar>();
        
        sceneManager.CreateObject(scene, "renderSettings")
            .AddComponent<RenderSettingsComponent>();
        
        sceneManager.CreateObject(scene, "editor")
            .AddComponent<EditorSelection>();

        sceneManager.CreateObject(scene, nameof(SceneSelector))
            .AddComponent<SceneSelector>();

        sceneManager.CreateObject(scene, nameof(ConvergenceProgressComponent))
            .AddComponent<ConvergenceProgressComponent>();

        sceneManager.CreateObject(scene, nameof(EditorProgressComponent))
            .AddComponent<EditorProgressComponent>();

#if PROFILING
        sceneManager.CreateObject(scene, nameof(ProfilerOverlay))
            .AddComponent<ProfilerOverlay>();
#endif

        loop.Run(scene);
    }
}
