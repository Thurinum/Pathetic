namespace Pathetic.Renderer;

public interface IInputCapture
{
    bool WantsCaptureMouse { get; }
}

internal sealed class NullInputCapture : IInputCapture
{
    public bool WantsCaptureMouse => false;
}
