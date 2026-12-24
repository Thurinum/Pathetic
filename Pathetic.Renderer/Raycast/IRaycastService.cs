namespace Pathetic.Renderer.Raycast;

/// <summary>
/// Renderer-neutral raycast API. Applications submit rays and receive neutral primitive hits
/// without depending on the active renderer's representation.
/// </summary>
public interface IRaycastService
{
    event Action<RaycastResponse>? ResultReceived;

    void Raycast(RaycastRequest request);
}
