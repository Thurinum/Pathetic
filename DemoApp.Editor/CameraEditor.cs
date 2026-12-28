using DemoApp.Components.Camera;
using Pathetic.Editor.Ui;
using Pathetic.Renderer.Camera;

namespace Pathetic.App.Editor;

public sealed class CameraEditor : Pathetic.Editor.Editor
{
    private const float MaxElevation = 89.9f;

    public override string MenuPath => "View/Camera";

    public override void Build(EditorUi ui)
    {
        CameraControls? controls = Scene?.Objects
            .SelectMany(obj => obj.Components)
            .OfType<CameraControls>()
            .FirstOrDefault();

        if (controls is null)
            return;

        controls.Parent.TryGetComponent(out CameraComponent? camera);

        ui.DragFloat3("Target", () => controls.Target, value => controls.Target = value, 0.05f);

        ui.SliderFloat("Azimuth", () => controls.AzimuthDegrees, value => controls.AzimuthDegrees = value, 0, 360);
        ui.SliderFloat("Elevation", () => controls.ElevationDegrees, value => controls.ElevationDegrees = value, -MaxElevation, MaxElevation);
        ui.SliderFloat("Distance", () => controls.Distance, value => controls.Distance = value, 1, 10);

        if (camera is not null)
        {
            ui.SliderFloat("Focus Distance", () => camera.FocusDistance, value => camera.FocusDistance = value, 0.0f, 20.0f);
            ui.SliderFloat("Aperture Radius", () => camera.ApertureRadius, value => camera.ApertureRadius = value, 0.0f, 0.5f);
        }
    }
}
