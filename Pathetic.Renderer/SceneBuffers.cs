using Pathetic.Renderer.Shaders.Gpu;

namespace Pathetic.Renderer;

/// <summary>
/// Neutral names for the shared scene resources used by shaders and uploaders.
/// </summary>
public static class SceneBuffers
{
    public static readonly BufferName Spheres = new("spheres");
    public static readonly BufferName Planes = new("planes");
    public static readonly BufferName Triangles = new("triangles");
    public static readonly BufferName Materials = new("materials");
    public static readonly BufferName MeshTransforms = new("meshTransforms");
    public static readonly BufferName BvhNodes = new("bvhNodes");
    public static readonly BufferName BvhPrimitiveRefs = new("bvhPrimitiveRefs");
    public static readonly BufferName Lights = new("lights");
    public static readonly BufferName RaycastHits = new("raycastHits");
}
