using System.Numerics;
using ImGuiNET;
using Pathetic.App.Input;
using Pathetic.SceneGraph;
using Pathetic.SceneGraph.Components;

namespace Pathetic.App.Components.Camera;

public class CameraControls(InputActions input) : Component
{
    private const float MinDistance = 0.1f;
    private const float MaxDistance = 100.0f;
    private const float MaxElevation = 89.9f;
    private const float PanSensitivity = 0.0015f;

    private Transform _transform = null!;
    private CameraComponent _camera = null!;
    
    public Vector3 Target { get; set; } = Vector3.Zero;
    public float Distance { get; set; } = 5.0f;
    public float AzimuthDegrees { get; set; }
    public float ElevationDegrees { get; set; }

    protected override void Setup()
    {
        _transform = Parent.GetComponent<Transform>();
        _camera = Parent.GetComponent<CameraComponent>();
    }

    protected override void Update(float deltaTime)
    {
        bool wantsCaptureMouse = ImGui.GetCurrentContext() != IntPtr.Zero && ImGui.GetIO().WantCaptureMouse;
        input.EditorViewport.Context.Enabled = !wantsCaptureMouse;
            
        Vector2 orbit = input.EditorViewport.Orbit.Value;
        if (input.EditorViewport.Shift.Value)
        {
            Pan();
        }
        else
        {
            AzimuthDegrees -= orbit.X;
            ElevationDegrees = Math.Clamp(ElevationDegrees - orbit.Y, -MaxElevation, MaxElevation);
        }

        Zoom();
        UpdateTransform();
    }

    private Vector3 OrbitDirection()
    {
        float a = float.DegreesToRadians(AzimuthDegrees);
        float e = float.DegreesToRadians(ElevationDegrees);
        
        // unit circle
        return new Vector3(
            MathF.Cos(e) * MathF.Sin(a), 
            MathF.Sin(e), 
            MathF.Cos(e) * MathF.Cos(a));
    }

    private void Pan()
    {
        Vector3 forward = -OrbitDirection();
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        Vector3 up = Vector3.Normalize(Vector3.Cross(right, forward));
        Vector2 pan = input.EditorViewport.Pan.Value;
        Target -= (right * pan.X + up * pan.Y) * (Distance * PanSensitivity);
    }

    private void Zoom()
    {
        float zoom = input.EditorViewport.Zoom.Value;
        Distance = Math.Clamp(Distance * MathF.Exp(-zoom), MinDistance, MaxDistance);
    }

    private void UpdateTransform()
    {
        Vector3 dir = OrbitDirection();
        _transform.Position = Target + dir * Distance;
        
        Vector3 forward = Vector3.Normalize(Target - _transform.Position);
        Matrix4x4 world = Matrix4x4.CreateWorld(_transform.Position, forward, Vector3.UnitY);
        _transform.Rotation = Quaternion.CreateFromRotationMatrix(world);
    }

    protected override void GUI()
    {
        ImGui.Begin("Camera");
        
        Vector3 target = Target;
        if (ImGui.DragFloat3("Target", ref target, 0.05f))
            Target = target;

        float azimuth = AzimuthDegrees;
        if (ImGui.SliderFloat("Azimuth", ref azimuth, 0, 360))
            AzimuthDegrees = azimuth;

        float elevation = ElevationDegrees;
        if (ImGui.SliderFloat("Elevation", ref elevation, -MaxElevation, MaxElevation))
            ElevationDegrees = elevation;
        
        float distance = Distance;
        if (ImGui.SliderFloat("Distance", ref distance, 1, 10))
            Distance = distance;

        float focusDistance = _camera.FocusDistance;
        if (ImGui.SliderFloat("Focus Distance", ref focusDistance, 0.0f, 20.0f))
            _camera.FocusDistance = focusDistance;

        float apertureRadius = _camera.ApertureRadius;
        if (ImGui.SliderFloat("Aperture Radius", ref apertureRadius, 0.0f, 0.5f))
            _camera.ApertureRadius = apertureRadius;

        ImGui.End();
    }
}
