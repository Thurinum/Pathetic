using Pathetic.Renderer.Primitives;
using System.Runtime.InteropServices;

namespace Pathetic.Renderer.Bvh;

// Everything here only exists to be shown by the profiler.
public sealed partial class SceneBvh
{
    private const int RootIndex = 0;
    private const int QualityDecimals = 2;
    private const float TraversalCost = 1f;
    private const float IntersectionCost = 1f;

    [ProfileTag("bvh.nodes")]
    internal int NodeCount => Nodes.Length;

    [ProfileTag("bvh.node_bytes")]
    internal int NodeBytes => MemoryMarshal.AsBytes(Nodes.AsSpan()).Length;

    [ProfileTag("bvh.primitive_refs")]
    internal int PrimitiveRefCount => PrimitiveRefs.Length;

    [ProfileTag("bvh.depth")]
    internal int Depth => Nodes.Length == 0 ? 0 : DepthOf(RootIndex);

    [ProfileTag("bvh.leaves")]
    internal int LeafCount => Nodes.Count(IsLeaf);

    [ProfileTag("bvh.avg_leaf_size")]
    internal float AverageLeafSize => LeafCount == 0 ? 0 : MathF.Round((float)PrimitiveRefs.Length / LeafCount, QualityDecimals);

    [ProfileTag("bvh.sah_cost")]
    internal float SahCost => Nodes.Length == 0 ? 0 : MathF.Round(Nodes.Sum(NodeCost) / SurfaceArea(Nodes[RootIndex]), QualityDecimals);

    private static bool IsLeaf(Gpu.BvhNode node) => node.PrimitiveCount > 0;

    private static float SurfaceArea(Gpu.BvhNode node) => new AxisAlignedBoundingBox(node.Min, node.Max).SurfaceArea;

    private static float NodeCost(Gpu.BvhNode node) =>
        SurfaceArea(node) * (IsLeaf(node) ? IntersectionCost * node.PrimitiveCount : TraversalCost);

    private int DepthOf(int nodeIndex)
    {
        Gpu.BvhNode node = Nodes[nodeIndex];
        return IsLeaf(node) ? 1 : 1 + Math.Max(DepthOf((int)node.Left), DepthOf((int)node.Right));
    }
}
