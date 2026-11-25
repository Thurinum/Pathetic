using System.Numerics;
using NeoVeldrid;
using Pathetic.App.RenderPasses;
using Pathetic.Renderer;
using Pathetic.Renderer.Graph;
using Pathetic.Renderer.Resources;

namespace Pathetic.App.Components.Camera;

public sealed class CameraProvider(RenderWindow window) : IResourceUploader
{
    private Gpu.Camera _data;

    public void Set(in Gpu.Camera data)
    {
        if (data.Equals(_data))
            return;

        _data = data;
        SetDirty(SceneChange.Content);
    }

    public Ray ScreenToCamera(Vector2 screenPosition01)
    {
        if (_data.TanHalfFov <= 0f)
            return new Ray(_data.Origin, -Vector3.UnitZ);

        float aspect = window.Height > 0 ? window.Width / (float)window.Height : 1f;
        float viewPlaneX = (2f * screenPosition01.X - 1f) * aspect * _data.TanHalfFov;
        float viewPlaneY = (1f - 2f * screenPosition01.Y) * _data.TanHalfFov;

        Vector3 direction = _data.Forward + viewPlaneX * _data.Right + viewPlaneY * _data.Up;
        return new Ray(_data.Origin, Vector3.Normalize(direction));
    }

    public IReadOnlyList<IResourceSpec> Resources { get; } =
    [
        UniformBufferSpec.Of<Gpu.Camera>(Gpu.Bindings.PathTracer.Camera)
    ];

    public SceneChange DirtyChanges { get; private set; } = SceneChange.All;
    public void SetDirty(SceneChange changes) => DirtyChanges |= changes;
    public void ClearDirty() => DirtyChanges = SceneChange.None;

    public void Upload(RenderContext ctx, DeviceBuffer buffer, bool resized)
    {
        ctx.Cmd.UpdateBuffer(buffer, 0, _data);
    }
}
