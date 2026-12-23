using System.Runtime.CompilerServices;
using NeoVeldrid;
using Pathetic.Renderer.Graph;
using Pathetic.Renderer.Resources;

namespace Pathetic.Renderer.Lighting;

public sealed class LightBufferUploader(string name, SceneLights sceneLights) : IStructuredBufferSpec
{
    public const string ResourceName = "lights";

    private uint _uploadedVersion = uint.MaxValue;
    private bool _isForcedDirty;

    public string Name => name;
    public uint Stride => (uint)Unsafe.SizeOf<Gpu.BvhPrimitiveRef>();
    public uint ElementCount => (uint)sceneLights.GetLights().Items.Length;
    public uint InitialCapacity => 16;
    public bool IsResizable => true;
    public bool IsDynamic => true;
    public IReadOnlyList<IResourceSpec> Resources => [this];

    public SceneChange DirtyChanges =>
        _isForcedDirty || sceneLights.GetLights().Version != _uploadedVersion
            ? SceneChange.Content
            : SceneChange.None;

    public void SetDirty(SceneChange changes) => _isForcedDirty |= changes != SceneChange.None;
    public void ClearDirty() => _isForcedDirty = false;

    public void Upload(RenderContext ctx, DeviceBuffer buffer, bool resized)
    {
        LightList lights = sceneLights.GetLights();
        if (lights.Items.Length > 0)
            ctx.Cmd.UpdateBuffer(buffer, 0, lights.Items);

        _uploadedVersion = lights.Version;
    }
}
