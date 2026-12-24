using System.Reflection;
using NeoVeldrid;
using Pathetic.EditorHost.Progress;
using Pathetic.Renderer;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.EditorHost;

public sealed class EditorHost(
    ImGuiHost gui,
    EditorMenu menu,
    EditorRegistry registry,
    SlowTaskService tasks,
    ProgressOverlay overlay,
    IEnumerable<IEditorUpdate> updates)
{
    private bool _initialized;

    public void Register(Assembly assembly) => registry.RegisterAssembly(assembly);

    public void Draw(Scene scene, float deltaTime, InputSnapshot input)
    {
        if (gui.IsHeadless)
        {
            foreach (IEditorUpdate update in updates)
                update.Update(deltaTime);

            tasks.UpdateTasks();
            return;
        }

        if (!_initialized)
        {
            gui.Initialize();
            _initialized = true;
        }

        foreach (IEditorUpdate update in updates)
            update.Update(deltaTime);

        tasks.UpdateTasks();

        gui.Begin(deltaTime, input);
        menu.Draw();
        registry.Draw(scene);
        overlay.Draw();
        gui.End();
    }
}
