using System.Numerics;

namespace Pathetic.Editor;

public enum EditorWindowPlacement
{
    Default,
    TopRight,
}

public sealed record EditorWindowOptions
{
    public Vector2? DefaultSize { get; init; }

    public Vector2? MinSize { get; init; }

    public EditorWindowPlacement Placement { get; init; }

    public float Margin { get; init; } = 10f;
}
