using System.Runtime.InteropServices;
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
    SnapshotBuffer<Gpu.PrimitiveRef> selections) : Component
{
    private readonly Dictionary<Component, Selection> _selections = [];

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
        Gpu.Ray ray = camera.ScreenToCamera(input.EditorViewport.MousePosition.Value.XY);
        raycast.Raycast(new RaycastRequest(ray, toggle));
    }

    private int _selectedItem = 0;
    protected override void GUI()
    {
        string[] names = [.. _selections.Keys.Select(s => s.GetType().Name)];
        ImGui.ListBox("Selections", ref _selectedItem, names, _selections.Count);
    }

    private void Select(RaycastResponse response)
    {
        if (!response.IsHit())
        {
            _selections.Clear();
            Upload();
            return;
        }

        Gpu.RaycastHit hit = response.Hit;

        ISparseSet set = hit.Primitive switch
        {
            Gpu.PrimitiveType.Sphere => spheres,
            Gpu.PrimitiveType.Triangle => triangles,
            _ => planes
        };

        if (!set.TryGetHandle((int)hit.Index, out Handle handle) || set.OwnerOf(handle) is not Component obj)
            return;

        if (response.Request.Toggle)
        {
            if (_selections.Remove(obj))
            {
                Upload();
                return;
            }
        }
        else
        {
            _selections.Clear();
        }

        _selections[obj] = new Selection(set, handle, hit.Primitive);
        Upload();
    }

    private void Upload()
    {
        List<Gpu.PrimitiveRef> entries = new(_selections.Count);
        List<Component> stale = [];

        foreach ((Component component, Selection selection) in _selections)
        {
            if (component.IsDestroyed || !selection.Set.TryGetDenseIndex(selection.Handle, out int denseIdx))
            {
                stale.Add(component);
                continue;
            }

            entries.Add(new Gpu.PrimitiveRef
            {
                Primitive = selection.Primitive,
                Index = (uint)denseIdx
            });
        }

        foreach (Component component in stale)
            _selections.Remove(component);

        selections.Set(CollectionsMarshal.AsSpan(entries));
    }

    private readonly record struct Selection(ISparseSet Set, Handle Handle, Gpu.PrimitiveType Primitive);
}
