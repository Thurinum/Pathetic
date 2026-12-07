using System.Numerics;
using DemoApp.Input;
using Pathetic.Renderer;
using Pathetic.SceneGraph;
using Pathetic.SceneGraph.Components;

namespace DemoApp.Components.Camera;

public class CameraControls(InputActions inputActions, ImGuiHost imgui) : Component
{
    private const float MinDistance = 0.1f;
    private const float MaxDistance = 100.0f;
    private const float MaxElevation = 89.9f;

    private Transform _transform = null!;
    
    public Vector3 Target { get; set; } = Vector3.Zero;
    public float Distance { get; set; } = 5.0f;
    public float AzimuthDegrees { get; set; }
    public float ElevationDegrees { get; set; }
    public float Speed { get; set; }

    protected override void Setup()
    {
        _transform = Parent.GetComponent<Transform>();
    }

    protected override void Update(float deltaTime)
    {
        inputActions.EditorViewport.Context.Enabled = !imgui.WantsCaptureMouse;
            
        Vector2 orbit = inputActions.EditorViewport.Orbit.Value;
        AzimuthDegrees -= orbit.X;
        ElevationDegrees = Math.Clamp(ElevationDegrees - orbit.Y, -MaxElevation, MaxElevation);

        float zoom = inputActions.EditorViewport.Zoom.Value;
        Distance = Math.Clamp(Distance * MathF.Exp(-zoom), MinDistance, MaxDistance);

        AzimuthDegrees += Speed * deltaTime;
        
        float a = float.DegreesToRadians(AzimuthDegrees);
        float e = float.DegreesToRadians(ElevationDegrees);
        
        // unit circle
        Vector3 dir = new(
            MathF.Cos(e) * MathF.Sin(a), 
            MathF.Sin(e), 
            MathF.Cos(e) * MathF.Cos(a));
        _transform.Position = Target + dir * Distance;
        
        Vector3 forward = Vector3.Normalize(Target - _transform.Position);
        Matrix4x4 world = Matrix4x4.CreateWorld(_transform.Position, forward, Vector3.UnitY);
        _transform.Rotation = Quaternion.CreateFromRotationMatrix(world);
    }
}
