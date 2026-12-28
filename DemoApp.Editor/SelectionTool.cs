using System.Runtime.InteropServices;
using DemoApp.Input;
using Pathetic.Editor;
using Pathetic.Renderer;
using Pathetic.Renderer.Buffers;
using Pathetic.Renderer.Camera;
using Pathetic.Renderer.Primitives;
using Pathetic.Renderer.Raycast;
using Pathetic.Renderer.Utils;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.App.Editor;

public sealed class SelectionTool : IEditorUpdate, IDisposable
{
    private readonly InputActions _input;
    private readonly SelectionInput _selectionInput;
    private readonly IInputCapture _inputCapture;
    private readonly IRaycastService _raycast;
    private readonly CameraProvider _camera;
    private readonly RenderScene _renderScene;
    private readonly SnapshotBuffer<Gpu.PrimitiveRef> _selections;
    private readonly HashSet<Selection> _selectionSet = [];

    public SelectionTool(
        InputActions input,
        SelectionInput selectionInput,
        IInputCapture inputCapture,
        IRaycastService raycast,
        CameraProvider camera,
        RenderScene primitives,
        SnapshotBuffer<Gpu.PrimitiveRef> selections)
    {
        _input = input;
        _selectionInput = selectionInput;
        _inputCapture = inputCapture;
        _raycast = raycast;
        _camera = camera;
        _renderScene = primitives;
        _selections = selections;

        _selectionInput.Select.Triggered += OnSelect;
        _raycast.ResultReceived += Select;
    }

    public IReadOnlyCollection<Selection> Selections => _selectionSet;

    public void Update(float deltaTime)
    {
        _selectionInput.Context.Enabled = !_inputCapture.WantsCaptureMouse;
    }

    public void Dispose()
    {
        _selectionInput.Select.Triggered -= OnSelect;
        _raycast.ResultReceived -= Select;
    }

    private void OnSelect() => TrySelect(toggle: _input.Viewport.Shift.Value);

    private void TrySelect(bool toggle)
    {
        Gpu.Ray ray = _camera.ScreenToCamera(_selectionInput.MousePosition.Value.XY);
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
            if (!_renderScene.TryGetSelectionRef(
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
