using System.Runtime.InteropServices;
using DemoApp.Components.Camera;
using DemoApp.Input;
using Pathetic.Renderer.Buffers;
using Pathetic.Renderer.Raycast;
using Pathetic.Renderer.Utils;

namespace Pathetic.App.Editor;

public sealed class SelectionTool : IDisposable
{
    private readonly InputActions _input;
    private readonly RaycastService _raycast;
    private readonly CameraProvider _camera;
    private readonly SparseSet<Gpu.Sphere> _spheres;
    private readonly SparseSet<Gpu.Plane> _planes;
    private readonly SparseSet<Gpu.Triangle> _triangles;
    private readonly SnapshotBuffer<Gpu.PrimitiveRef> _selections;
    private readonly HashSet<Selection> _selectionSet = [];

    public SelectionTool(
        InputActions input,
        RaycastService raycast,
        CameraProvider camera,
        SparseSet<Gpu.Sphere> spheres,
        SparseSet<Gpu.Plane> planes,
        SparseSet<Gpu.Triangle> triangles,
        SnapshotBuffer<Gpu.PrimitiveRef> selections)
    {
        _input = input;
        _raycast = raycast;
        _camera = camera;
        _spheres = spheres;
        _planes = planes;
        _triangles = triangles;
        _selections = selections;

        _input.EditorViewport.Select.Triggered += OnSelect;
        _raycast.ResultReceived += Select;
    }

    public IReadOnlyCollection<Selection> Selections => _selectionSet;

    public void Dispose()
    {
        _input.EditorViewport.Select.Triggered -= OnSelect;
        _raycast.ResultReceived -= Select;
    }

    private void OnSelect() => TrySelect(toggle: _input.EditorViewport.Shift.Value);

    private void TrySelect(bool toggle)
    {
        Gpu.Ray ray = _camera.ScreenToCamera(_input.EditorViewport.MousePosition.Value.XY);
        _raycast.Raycast(new RaycastRequest(ray, toggle));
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
            Gpu.PrimitiveType.Sphere => _spheres,
            Gpu.PrimitiveType.Triangle => _triangles,
            _ => _planes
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

        _selections.Set(CollectionsMarshal.AsSpan(entries));
    }

    public readonly record struct Selection(ISparseSet Set, Handle Handle, Gpu.PrimitiveType Primitive);
}
