using ImGuiNET;
using DemoApp.Scenes;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.App.Editor;

public sealed class SceneEditor(SceneFactory sceneFactory) : Pathetic.EditorHost.Editor<SceneManager>
{
    private const string WindowTitle = "Scene";
    private const int InitialSceneIndex = 0;

    private IReadOnlyList<SceneObject> _content = [];
    private int _selected = -1;

    public override string MenuPath => "View/Scene";

    protected override void OnSceneChanged()
    {
        if (Target is null || Scene is null)
            return;

        if (Scene.Objects.Count == 0)
        {
            Load(InitialSceneIndex);
            return;
        }

        _selected = InitialSceneIndex;
        _content = [.. Scene.Objects];
    }

    public override void Draw()
    {
        if (Target is null || Scene is null || _selected < 0)
            return;

        IReadOnlyList<ISceneDefinition> definitions = sceneFactory.Definitions;
        if (!ImGui.Begin(WindowTitle))
        {
            ImGui.End();
            return;
        }

        if (ImGui.BeginCombo("##scene", NameOf(definitions[_selected])))
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                if (ImGui.Selectable(NameOf(definitions[i]), i == _selected) && i != _selected)
                    Load(i);
            }

            ImGui.EndCombo();
        }

        ImGui.End();
    }

    private void Load(int index)
    {
        if (Target is null || Scene is null)
            return;

        foreach (SceneObject obj in _content)
            Target.DestroyLater(Scene, obj);

        _selected = index;
        _content = sceneFactory.Populate(Scene, sceneFactory.Definitions[index]);
    }

    private static string NameOf(ISceneDefinition definition) => definition.GetType().Name.Replace("Scene", string.Empty);
}
