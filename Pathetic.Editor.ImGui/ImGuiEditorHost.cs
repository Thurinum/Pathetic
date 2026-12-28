using System.Reflection;
using NeoVeldrid;
using Pathetic.Editor.ImGui.Progress;
using Pathetic.Editor.Ui;
using Pathetic.SceneGraph.Scenes;
using static ImGuiNET.ImGui;

namespace Pathetic.Editor.ImGui;

public sealed class ImGuiEditorHost(
    ImGuiHost gui,
    EditorRuntime runtime,
    EditorMenu menu,
    ImGuiEditorMenu menuRenderer,
    ImGuiEditorUiRenderer uiRenderer,
    ProgressOverlay overlay)
{
    private bool _initialized;

    public void Register(Assembly assembly) => runtime.Register(assembly);

    public void Draw(Scene scene, float deltaTime, InputSnapshot input)
    {
        runtime.Update(deltaTime);

        if (gui.IsHeadless)
            return;

        if (!_initialized)
        {
            gui.Initialize();
            _initialized = true;
        }

        runtime.SyncScene(scene);

        gui.Begin(deltaTime, input);
        menuRenderer.Draw();

        foreach (Editor editor in runtime.Editors)
        {
            if (editor.MenuPath is not { } path || !menu.IsOpen(path))
                continue;

            DrawEditor(editor);
        }

        overlay.Draw();
        gui.End();
    }

    private void DrawEditor(Editor editor)
    {
        if (editor.WindowOptions is { } options)
            uiRenderer.ApplyWindowOptions(options);

        if (Begin(editor.Title))
        {
            EditorUi ui = new();
            editor.Build(ui);
            uiRenderer.Render(ui);
        }

        End();
    }
}
