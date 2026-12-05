using System.Numerics;
using Pathetic.Renderer.Buffers;

namespace Pathetic.App;

public readonly record struct RaycastRequest(Gpu.Ray Ray, bool Toggle);

public readonly record struct RaycastResponse(RaycastRequest Request, Gpu.RaycastHit Hit)
{
    public bool IsHit() => Hit.T < 1e29f;
}

public sealed class RaycastService(GpuReadback<Gpu.RaycastHit> readback)
{
    private static readonly Gpu.Ray IdleRay = new() { Origin = Vector3.Zero, Direction = -Vector3.UnitZ };

    private readonly Queue<RaycastRequest> _queued = new();
    private RaycastRequest? _inFlight;

    internal Gpu.Ray Request => _inFlight is { } inFlight 
        ? inFlight.Ray 
        : _queued.Count > 0 ? _queued.Peek().Ray : IdleRay;

    internal bool AwaitingResult => _inFlight is not null;

    internal bool HasWork => _inFlight is not null || _queued.Count > 0;

    public event Action<RaycastResponse>? ResultReceived;

    public void Raycast(RaycastRequest request) => _queued.Enqueue(request);

    internal void Poll()
    {
        if (readback.TryRead(out Gpu.RaycastHit hit) && _inFlight is { } request)
        {
            _inFlight = null;
            ResultReceived?.Invoke(new RaycastResponse(request, hit));
        }

        if (_inFlight is null && _queued.TryDequeue(out RaycastRequest next))
            _inFlight = next;
    }
}
