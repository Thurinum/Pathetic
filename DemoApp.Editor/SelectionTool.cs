using System.Runtime.InteropServices;
using DemoApp.Input;
using Pathetic.Renderer.Buffers;
using Pathetic.Renderer.Camera;
using Pathetic.Renderer.Primitives;
using Pathetic.Renderer.Raycast;
using Pathetic.Renderer.Utils;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.App.Editor;

public sealed class SelectionTool : IDisposable
{
    private readonly InputActions _input;
    private readonly IRaycastService _raycast;
    private readonly CameraProvider _camera;
    private readonly PrimitiveSync _primitives;
    private readonly SnapshotBuffer<Gpu.PrimitiveRef> _selections;
    private readonly HashSet<Selection> _selectionSet = [];

    public SelectionTool(
        InputActions input,
        IRaycastService raycast,
        CameraProvider camera,
        PrimitiveSync primitives,
        SnapshotBuffer<Gpu.PrimitiveRef> selections)
    {
        _input = input;
        _raycast = raycast;
        _camera = camera;
        _primitives = primitives;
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
        _raycast.Raycast(new RaycastRequest(ray.Origin, ray.Direction, toggle));
    }

    private void Select(RaycastResponse response)
    {
        if (!response.Hit.IsHit)
        {
            _selectionSet.Clear();
            Upload();
            return;
        }

        var selection = new Selection(response.Hit.Primitive, response.Hit.Part, response.Hit.Owner);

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
            if (!_primitives.TryGetSelectionRef(
                    selection.Primitive,
                    selection.Part,
                    out Gpu.PrimitiveType type,
                    out uint index))
            {
                stale.Add(selection);
                continue;
            }

            entries.Add(new Gpu.PrimitiveRef
            {
                Primitive = type,
                Index = index
            });
        }

        foreach (Selection selection in stale)
            _selectionSet.Remove(selection);

        _selections.Set(CollectionsMarshal.AsSpan(entries));
    }

    public readonly record struct Selection(
        PrimitiveInstanceId Primitive,
        int Part,
        SceneObject? Owner);
}
