using System.Numerics;
using NeoVeldrid;

namespace Pathetic.Renderer;

internal sealed class EmptyInputSnapshot : InputSnapshot
{
    public static EmptyInputSnapshot Instance { get; } = new();

    public IReadOnlyList<KeyEvent> KeyEvents => [];
    public IReadOnlyList<MouseEvent> MouseEvents => [];
    public IReadOnlyList<char> KeyCharPresses => [];
    public Vector2 MousePosition => Vector2.Zero;
    public float WheelDelta => 0;

    public bool IsMouseDown(MouseButton button) => false;
}
