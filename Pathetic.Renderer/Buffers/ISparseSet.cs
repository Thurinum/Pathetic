namespace Pathetic.Renderer.Buffers;

public interface ISparseSet
{
    bool TryGetHandle(int denseIdx, out Handle handle);
    bool TryGetDenseIndex(Handle handle, out int denseIdx);
    object? OwnerOf(Handle handle);
}
