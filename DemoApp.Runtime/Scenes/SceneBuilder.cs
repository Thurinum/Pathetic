using Pathetic.Renderer.Utils;
using System.Numerics;
using DemoApp.Components.Camera;
using NeoVeldrid;
using Pathetic.Renderer;
using Pathetic.Renderer.Assets;
using Pathetic.Renderer.Camera;
using Pathetic.Renderer.Components;
using Pathetic.Renderer.Primitives;
using Pathetic.SceneGraph.Scenes;

namespace DemoApp.Scenes;

public sealed class SceneBuilder(SceneManager manager, Scene scene, ObjLoader objLoader)
{
    private const string CameraName = "camera";
    private const string SphereName = "sphere";
    private const string PlaneName = "plane";
    private const float RoomPlaneSize = 2f;

    private readonly List<SceneObject> _created = [];

    public IReadOnlyList<SceneObject> Created => _created;

    public void AddSphere(Vector3 position, float radius, Gpu.Material material)
    {
        var obj = Create(SphereName);
        obj.Transform.Position = position;

        var primitive = obj.AddComponent<PrimitiveComponent>();
        primitive.Primitive = new Gpu.Sphere { Radius = radius };
        primitive.Material = material;
    }

    public void AddPlane(Vector3 position, Quaternion rotation, float size = RoomPlaneSize, RgbaByte? albedo = null)
    {
        var obj = Create(PlaneName);
        obj.Transform.Position = position;
        obj.Transform.Rotation = rotation;

        Vector3 u = Vector3.Transform(Vector3.UnitX, rotation) * (size * 0.5f);
        Vector3 v = Vector3.Transform(Vector3.UnitY, rotation) * (size * 0.5f);

        var primitive = obj.AddComponent<PrimitiveComponent>();
        primitive.Primitive = new Gpu.Plane
        {
            Center = position,
            U = u,
            V = v
        };
        primitive.Material = albedo is { } color
            ? Gpu.Material.Default with { Albedo = color }
            : Gpu.Material.Default;
    }

    public void AddModel(string model, Vector3 position, float scale, Quaternion? rotation = null, RgbaByte? albedo = null)
    {
        var obj = Create(model);
        obj.Transform.Position = position;
        obj.Transform.Scale = new Vector3(scale);

        if (rotation is { } orientation)
            obj.Transform.Rotation = orientation;

        MeshAsset asset = objLoader.Load(model);
        Gpu.Material material = albedo is { } color
            ? asset.Material with { Albedo = color }
            : asset.Material;

        var primitive = obj.AddComponent<PrimitiveComponent>();
        primitive.Primitive = new MeshPrimitive(asset);
        primitive.Material = material;
    }

    public void AddRoom()
    {
        AddPlane(new(0, -1, 0), Quaternion.FromEuler(new(-90, 0, 0)));
        AddPlane(new(0, 1, 0), Quaternion.FromEuler(new(90, 0, 0)));
        AddPlane(new(-1, 0, 0), Quaternion.FromEuler(new(0, 90, 0)));
        AddPlane(new(1, 0, 0), Quaternion.FromEuler(new(0, -90, 0)));
        AddPlane(new(0, 0, -1), Quaternion.FromEuler(new(0, 0, 0)));
    }

    internal void AddCamera(OrbitCameraDefinition definition)
    {
        var camera = Create(CameraName);
        camera.AddComponent<CameraComponent>();

        var orbit = camera.AddComponent<CameraControls>();
        orbit.Target = definition.Target;
        orbit.Distance = definition.Distance;
        orbit.AzimuthDegrees = definition.AzimuthDegrees;
        orbit.ElevationDegrees = definition.ElevationDegrees;
    }

    private SceneObject Create(string name)
    {
        SceneObject obj = manager.CreateObject(scene, name);
        _created.Add(obj);
        return obj;
    }
}
