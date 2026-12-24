using System.Numerics;

namespace Pathetic.Renderer.Raycast;

public readonly record struct RaycastRequest(Vector3 Origin, Vector3 Direction, bool Toggle = false);
