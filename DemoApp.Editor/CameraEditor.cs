using System.Numerics;
using ImGuiNET;
using DemoApp.Components.Camera;
using Pathetic.Renderer.Camera;

namespace Pathetic.App.Editor;

public sealed class CameraEditor : Pathetic.EditorHost.Editor
{
    private const float MaxElevation = 89.9f;

    public override string MenuPath => "View/Camera";

    public override void Draw()
    {
        CameraControls? controls = Scene?.Objects
            .SelectMany(obj => obj.Components)
            .OfType<CameraControls>()
            .FirstOrDefault();

        if (controls is null)
            return;

        controls.Parent.TryGetComponent(out CameraComponent? camera);

        if (ImGui.Begin("Camera"))
        {
            Vector3 target = controls.Target;
            if (ImGui.DragFloat3("Target", ref target, 0.05f))
                controls.Target = target;

            float azimuth = controls.AzimuthDegrees;
            if (ImGui.SliderFloat("Azimuth", ref azimuth, 0, 360))
                controls.AzimuthDegrees = azimuth;

            float elevation = controls.ElevationDegrees;
            if (ImGui.SliderFloat("Elevation", ref elevation, -MaxElevation, MaxElevation))
                controls.ElevationDegrees = elevation;

            float distance = controls.Distance;
            if (ImGui.SliderFloat("Distance", ref distance, 1, 10))
                controls.Distance = distance;

            float speed = controls.Speed;
            if (ImGui.SliderFloat("Speed", ref speed, -250, 250))
                controls.Speed = speed;

            if (camera is not null)
            {
                float focusDistance = camera.FocusDistance;
                if (ImGui.SliderFloat("Focus Distance", ref focusDistance, 0.0f, 20.0f))
                    camera.FocusDistance = focusDistance;

                float apertureRadius = camera.ApertureRadius;
                if (ImGui.SliderFloat("Aperture Radius", ref apertureRadius, 0.0f, 0.5f))
                    camera.ApertureRadius = apertureRadius;
            }
        }

        ImGui.End();
    }
}
