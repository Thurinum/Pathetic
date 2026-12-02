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
    private readonly HashSet<Selection> _selectionSet = [];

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
        string[] names = [.. _selectionSet.Select(selection => selection.Set.OwnerOf(selection.Handle)?.GetType().Name ?? "Unknown")];
        ImGui.ListBox("Selections", ref _selectedItem, names, names.Length);
    }

    private void Select(RaycastResponse response)
    {
        if (!response.IsHit())
        {
            _selectionSet.Clear();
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

        if (!set.TryGetHandle((int)hit.Index, out Handle handle))
            return;

        Selection selection = new(set, handle, hit.Primitive);

        if (response.Request.Toggle)
        {
            if (_selectionSet.Remove(selection))
            {
                Upload();
                return;
            }
        }
        else
        {
            _selectionSet.Clear();
        }

        _selectionSet.Add(selection);
        Upload();
    }

    private void Upload()
    {
        List<Gpu.PrimitiveRef> entries = new(_selectionSet.Count);
        List<Selection> stale = [];

        foreach (Selection selection in _selectionSet)
        {
            if (!selection.Set.TryGetDenseIndex(selection.Handle, out int denseIdx))
            {
                stale.Add(selection);
                continue;
            }

            entries.Add(new Gpu.PrimitiveRef
            {
                Primitive = selection.Primitive,
                Index = (uint)denseIdx
            });
        }

        foreach (Selection selection in stale)
            _selectionSet.Remove(selection);

        selections.Set(CollectionsMarshal.AsSpan(entries));
    }

    private readonly record struct Selection(ISparseSet Set, Handle Handle, Gpu.PrimitiveType Primitive);
}
