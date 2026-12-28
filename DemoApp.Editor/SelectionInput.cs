using Pathetic.Input;

namespace Pathetic.App.Editor;

public sealed class SelectionInput
{
    public InputAction_Bool Select { get; } = new()
    {
        Name = "Select",
        Bindings =
        [
            new InputBindingSpec(Handle("Mouse and Keyboard",
                    "MouseLeft"),
                [
                ],
                [
                ]),
        ],
        Processors =
        [
        ],
        Triggers =
        [
            new Press<bool>()
        ],
    };

    public InputAction_Vector2 MousePosition { get; } = new()
    {
        Name = "MousePosition",
        Bindings =
        [
            new InputBindingSpec(Handle("Mouse and Keyboard",
                    "MousePosition01"),
                [
                ],
                [
                ]),
        ],
        Processors =
        [
        ],
        Triggers =
        [
        ],
    };

    public InputContext Context { get; }

    public SelectionInput()
    {
        Context = new InputContext
        {
            Name = "Selection",
            Enabled = true,
            Actions = [Select, MousePosition],
        };
    }

    private static InputValueHandle Handle(string device, string control) => new(device, control);
}
