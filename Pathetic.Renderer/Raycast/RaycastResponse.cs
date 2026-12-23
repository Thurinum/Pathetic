namespace Pathetic.Renderer.Raycast;

public readonly record struct RaycastResponse(RaycastRequest Request, Gpu.RaycastHit Hit)
{
    public bool IsHit() => Hit.T < 1e29f;
}
