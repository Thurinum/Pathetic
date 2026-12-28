using Pathetic.Editor.Ui;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Editor;

public abstract class Editor
{
    public abstract string? MenuPath { get; }

    public virtual string Title => MenuPath is { } path
        ? path[(path.LastIndexOf('/') + 1)..]
        : GetType().Name;

    public virtual EditorWindowOptions? WindowOptions => null;

    public Scene? Scene { get; internal set; }

    public abstract void Build(EditorUi ui);

    internal virtual void BindTarget(object? target) { }

    protected internal virtual void OnSceneChanged() { }
}

public abstract class Editor<T> : Editor where T : class
{
    public T? Target { get; protected internal set; }

    internal override void BindTarget(object? target) => Target = target as T;
}
