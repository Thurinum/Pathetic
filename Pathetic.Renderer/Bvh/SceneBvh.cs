namespace Pathetic.Renderer.Bvh;

public sealed partial class SceneBvh
{
    private readonly List<IBvhPrimitiveSource> _sources = [];
    private readonly Dictionary<IBvhPrimitiveSource, uint> _revisions = [];
    private bool Built { get; set; }

    public uint Version { get; private set; }
    public Gpu.BvhNode[] Nodes { get; private set; } = [];
    public Gpu.BvhPrimitiveRef[] PrimitiveRefs { get; private set; } = [];

    public bool IsDirty =>
        !Built
        || _sources.Any(source =>
            !_revisions.TryGetValue(source, out uint revision) || revision != source.Revision);

    public void AddSource(IBvhPrimitiveSource source)
    {
        if (_sources.Contains(source))
            return;

        _sources.Add(source);
        Built = false;
    }

    [Profile]
    public void Rebuild()
    {
        _revisions.Clear();

        List<BvhPrimitiveRef> references = [];

        foreach (IBvhPrimitiveSource source in _sources)
        {
            source.CollectPrimitives(references);
            _revisions[source] = source.Revision;
        }

        List<Gpu.BvhNode> nodes = [];
        List<Gpu.BvhPrimitiveRef> primitiveRefs = [];

        if (references.Count > 0)
        {
            BvhNode root = BvhBuilder.Build(references);
            root.Flatten(nodes, primitiveRefs);
        }

        Nodes = nodes.ToArray();
        PrimitiveRefs = primitiveRefs.ToArray();
        Built = true;
        Version++;
    }
}
