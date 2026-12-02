using ImGuiNET;
using Pathetic.App.Components.Camera;
using Pathetic.App.Input;
using Pathetic.Renderer.Buffers;
using Pathetic.Renderer.Utils;
using Pathetic.SceneGraph.Components;

namespace Pathetic.App.Components.GUI;

public class EditorSelection(InputActions input, RaycastService raycast, CameraProvider camera,
    SparseSet<Gpu.Sphere> spheres,
    SparseSet<Gpu.Plane> planes,
    SparseSet<Gpu.Triangle> triangles,
    SnapshotBuffer<Gpu.SelectionEntry> selections) : Component
{
    private readonly Dictionary<Component, Gpu.SelectionEntry> _selectionSet = [];
    private bool _isToggle = false;
    
    protected override void Setup()
    {
        input.EditorViewport.Select.Triggered += OnSelect;
        input.EditorViewport.ToggleSelect.Triggered += OnToggleSelect;
        raycast.ResultReceived += Select;
    }

    protected override void Cleanup()
    {
        input.EditorViewport.Select.Triggered -= OnSelect;
        input.EditorViewport.ToggleSelect.Triggered -= OnToggleSelect;
        raycast.ResultReceived -= Select;
    }

    private void OnSelect() => TrySelect(toggle: false);
    private void OnToggleSelect() => TrySelect(toggle: true);

    private void TrySelect(bool toggle)
    {
        _isToggle = toggle;
        Gpu.Ray ray = camera.ScreenToCamera(input.EditorViewport.MousePosition.Value.XY);
        raycast.Raycast(ray);
    }

    private int _selectedItem = 0;
    protected override void GUI()
    {
        string[] names = [.. _selectionSet.Keys.Select(s => s.GetType().Name)];
        ImGui.ListBox("Selections", ref _selectedItem, names, _selectionSet.Count);
    }

    private void Select(Gpu.RaycastHit hit)
    {
        if (hit.T >= 1e29f)
        {
            _selectionSet.Clear();
            Upload();
            return;
        }

        bool isSphere = hit.Primitive == Gpu.PrimitiveType.Sphere;
        bool isTriangle = hit.Primitive == Gpu.PrimitiveType.Triangle;
        Handle handle;
        bool found = isSphere ? spheres.TryGetHandle((int)hit.Index, out handle)
            : isTriangle ? triangles.TryGetHandle((int)hit.Index, out handle)
            : planes.TryGetHandle((int)hit.Index, out handle);

        if (!found)
            return;

        Component obj = (Component)(isSphere ? spheres.OwnerOf(handle)
            : isTriangle ? triangles.OwnerOf(handle)
            : planes.OwnerOf(handle))!;

        if (_isToggle)
        {
            if (_selectionSet.Remove(obj))
            {
                Upload();
                return;
            }
        }
        else
        {
            _selectionSet.Clear();
        }

        _selectionSet[obj] = new Gpu.SelectionEntry
        {
            Primitive = hit.Primitive,
            Index = hit.Index
        };
        Upload();
    }

    private void Upload() => selections.Set([.. _selectionSet.Values]);
}
