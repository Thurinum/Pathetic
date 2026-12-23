using System.Numerics;
using Pathetic.Renderer.Buffers;
using Pathetic.Renderer.Primitives;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.Renderer.Raycast;

public sealed class RaycastService(
    GpuReadback<Gpu.RaycastHit> readback,
    PrimitiveSync primitives) : IRaycastService
{
    private static readonly Gpu.Ray IdleRay = new() { Origin = Vector3.Zero, Direction = -Vector3.UnitZ };

    private readonly Queue<RaycastRequest> _queued = new();
    private RaycastRequest? _inFlight;

    internal Gpu.Ray Request => _inFlight is { } inFlight
        ? new Gpu.Ray { Origin = inFlight.Origin, Direction = inFlight.Direction }
        : _queued.Count > 0
            ? new Gpu.Ray { Origin = _queued.Peek().Origin, Direction = _queued.Peek().Direction }
            : IdleRay;

    internal bool AwaitingResult => _inFlight is not null;

    internal bool HasWork => _inFlight is not null || _queued.Count > 0;

    public event Action<RaycastResponse>? ResultReceived;

    public void Raycast(RaycastRequest request) => _queued.Enqueue(request);

    internal void Poll()
    {
        if (readback.TryRead(out Gpu.RaycastHit hit) && _inFlight is { } request)
        {
            _inFlight = null;
            RaycastHit result = Resolve(hit);
            ResultReceived?.Invoke(new RaycastResponse(request, result));
        }

        if (_inFlight is null && _queued.TryDequeue(out RaycastRequest next))
            _inFlight = next;
    }

    private RaycastHit Resolve(Gpu.RaycastHit hit)
    {
        if (hit.T >= 1e29f)
            return RaycastHit.Miss;

        return primitives.TryResolveHit(hit.Primitive, hit.Index, out PrimitiveInstanceId id, out int part, out SceneObject? owner)
            ? new RaycastHit(hit.T, id, part, owner)
            : RaycastHit.Miss;
    }
}
