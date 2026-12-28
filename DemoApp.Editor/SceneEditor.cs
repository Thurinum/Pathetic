using DemoApp.Scenes;
using Pathetic.Editor.Ui;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.App.Editor;

public sealed class SceneEditor(SceneFactory sceneFactory) : Pathetic.Editor.Editor<SceneManager>
{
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

    public override void Build(EditorUi ui)
    {
        if (Target is null || Scene is null || _selected < 0)
            return;

        string[] names = [.. sceneFactory.Definitions.Select(NameOf)];
        ui.Combo("##scene", names, () => _selected, index =>
        {
            if (index != _selected)
                Load(index);
        });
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
