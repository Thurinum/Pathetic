using System.Numerics;
using Pathetic.Renderer.Buffers;

namespace Pathetic.App;

public sealed class RaycastService(GpuReadback<Gpu.RaycastHit> readback)
{
    private Gpu.Ray _request = new() { Origin = Vector3.Zero, Direction = -Vector3.UnitZ };
    
    internal Gpu.Ray Request => _request;
    internal bool AwaitingResult { get; private set; }
    
    public event Action<Gpu.RaycastHit>? ResultReceived;

    public void Raycast(Gpu.Ray ray)
    {
        _request.Origin = ray.Origin;
        _request.Direction = ray.Direction;
        AwaitingResult = true;
    }
    
    internal void Poll()
    {
        readback.Wait();

        if (!readback.TryRead(out Gpu.RaycastHit hit))
            return;

        AwaitingResult = false;
        ResultReceived?.Invoke(hit);
    }
}
