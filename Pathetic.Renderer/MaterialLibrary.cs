using Pathetic.Renderer.Buffers;

namespace Pathetic.Renderer;

public sealed class MaterialLibrary(StructuredBuffer<Gpu.Material> materials)
{
    private readonly Dictionary<Gpu.Material, uint> _ids = [];

    // TODO: materials are never evicted; animating a Material leaks one buffer entry per value.
    public uint GetOrAdd(Gpu.Material material)
    {
        if (_ids.TryGetValue(material, out uint id))
            return id;

        id = (uint)materials.Add(material);
        _ids.Add(material, id);
        return id;
    }
}
