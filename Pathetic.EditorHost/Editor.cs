using Pathetic.SceneGraph.Scenes;

namespace Pathetic.EditorHost;

public abstract class Editor
{
    public abstract string? MenuPath { get; }
    public Scene? Scene { get; internal set; }

    public abstract void Draw();

    internal virtual void BindTarget(object? target) { }

    protected internal virtual void OnSceneChanged() { }
}

public abstract class Editor<T> : Editor where T : class
{
    public T? Target { get; protected internal set; }

    internal override void BindTarget(object? target) => Target = target as T;
}
