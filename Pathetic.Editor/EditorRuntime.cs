using System.Reflection;
using Pathetic.Editor.Progress;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Editor;

public sealed class EditorRuntime(
    EditorRegistry registry,
    SlowTaskService tasks,
    IEnumerable<IEditorUpdate> updates)
{
    public IReadOnlyList<Editor> Editors => registry.Editors;

    public void Register(Assembly assembly) => registry.RegisterAssembly(assembly);

    public void Update(float deltaTime)
    {
        foreach (IEditorUpdate update in updates)
            update.Update(deltaTime);

        tasks.UpdateTasks();
    }

    public void SyncScene(Scene scene) => registry.SyncScene(scene);
}
