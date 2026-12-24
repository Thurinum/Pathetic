using System.Numerics;
using Pathetic.Renderer.Buffers;

namespace Pathetic.Renderer.MeshTransforms;

public sealed class MeshTransformLibrary
{
    public const uint Identity = 0;

    private readonly StructuredBuffer<Gpu.MeshTransform> _transforms;
    private readonly Stack<uint> _free = [];

    public MeshTransformLibrary(StructuredBuffer<Gpu.MeshTransform> transforms)
    {
        _transforms = transforms;
        _transforms.Add(MeshTransformExtensions.FromMatrix(Matrix4x4.Identity));
    }

    public uint Add(in Gpu.MeshTransform transform)
    {
        if (_free.Count > 0)
        {
            uint index = _free.Pop();
            _transforms.UpdateAt((int)index, transform);
            return index;
        }

        return (uint)_transforms.Add(transform);
    }

    public void Update(uint index, in Gpu.MeshTransform transform) => _transforms.UpdateAt((int)index, transform);

    public void Remove(uint index)
    {
        if (index != Identity)
            _free.Push(index);
    }
}
