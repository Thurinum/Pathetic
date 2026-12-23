namespace Pathetic.Renderer.Primitives;

[Flags]
public enum PrimitiveChange
{
    None = 0,
    Added = 1 << 0,
    Removed = 1 << 1,
    Transform = 1 << 2,
    Material = 1 << 3,
    Data = 1 << 4,
}

public readonly record struct PrimitiveUpdate(
    PrimitiveInstanceId Id,
    PrimitiveChange Change,
    PrimitiveInstance Instance);

public sealed class SceneDelta(IReadOnlyList<PrimitiveUpdate> changes)
{
    public static readonly SceneDelta Empty = new([]);

    public IReadOnlyList<PrimitiveUpdate> Changes { get; } = changes;
    public bool IsEmpty => Changes.Count == 0;
}
