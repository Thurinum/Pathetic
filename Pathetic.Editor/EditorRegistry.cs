using Microsoft.Extensions.DependencyInjection;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Editor;

public sealed class EditorRegistry
{
    private readonly List<Editor> _editors = [];

    public EditorRegistry(IEnumerable<Editor> editors, IServiceProvider services, EditorMenu menu)
    {
        foreach (Editor editor in editors)
        {
            if (TargetType(editor.GetType()) is { } targetType)
                editor.BindTarget(services.GetRequiredService(targetType));

            _editors.Add(editor);

            if (editor.MenuPath is { } path)
                menu.Register(path);
        }

        _editors.Sort((left, right) => string.CompareOrdinal(left.MenuPath, right.MenuPath));
    }

    public IReadOnlyList<Editor> Editors => _editors;

    public void SyncScene(Scene scene)
    {
        foreach (Editor editor in _editors)
        {
            if (ReferenceEquals(editor.Scene, scene))
                continue;

            editor.Scene = scene;
            editor.OnSceneChanged();
        }
    }

    private static Type? TargetType(Type editorType)
    {
        for (Type? type = editorType; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Editor<>))
                return type.GetGenericArguments()[0];
        }

        return null;
    }
}
