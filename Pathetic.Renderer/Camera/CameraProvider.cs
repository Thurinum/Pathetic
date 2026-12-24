using System.Numerics;
using NeoVeldrid;
using Pathetic.Renderer.Graph;
using Pathetic.Renderer.Resources;

namespace Pathetic.Renderer.Camera;

public sealed class CameraProvider(RenderWindow window) : IResourceUploader
{
    public const string ResourceName = "camera";

    private Gpu.Camera _data;

    public void Set(in Gpu.Camera data)
    {
        if (data.Equals(_data))
            return;

        _data = data;
        SetDirty(SceneChange.Content);
    }

    public Gpu.Ray ScreenToCamera(Vector2 screenPosition01)
    {
        if (_data.TanHalfFov <= 0f)
            return new Gpu.Ray { Origin = _data.Origin, Direction = -Vector3.UnitZ };

        float aspect = window.Height > 0 ? window.Width / (float)window.Height : 1f;
        float viewPlaneX = (2f * screenPosition01.X - 1f) * aspect * _data.TanHalfFov;
        float viewPlaneY = (1f - 2f * screenPosition01.Y) * _data.TanHalfFov;

        Vector3 direction = _data.Forward + viewPlaneX * _data.Right + viewPlaneY * _data.Up;
        return new Gpu.Ray { Origin = _data.Origin, Direction = Vector3.Normalize(direction) };
    }

    public IReadOnlyList<IResourceSpec> Resources { get; } =
    [
        UniformBufferSpec.Of<Gpu.Camera>(new Gpu.UniformBufferName(ResourceName))
    ];

    public SceneChange DirtyChanges { get; private set; } = SceneChange.All;
    public void SetDirty(SceneChange changes) => DirtyChanges |= changes;
    public void ClearDirty() => DirtyChanges = SceneChange.None;

    public void Upload(RenderContext ctx, DeviceBuffer buffer, bool resized)
    {
        ctx.Cmd.UpdateBuffer(buffer, 0, _data);
    }
}
