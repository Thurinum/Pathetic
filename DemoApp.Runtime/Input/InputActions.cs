using Pathetic.Input;

namespace DemoApp.Input;

public sealed class InputActions
{
    public ViewportContext Viewport { get; } = new();
    public InputContext[] All { get; }
    
    public InputActions()
    {
        All = [Viewport.Context];
    }
    
    public sealed class ViewportContext
    {
        public InputAction_Bool Focus { get; } = new()
        {
            Name = "Focus",
            Bindings =
            [
                new InputBindingSpec(Handle("Mouse and Keyboard",
                        "F"),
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

        public InputAction_Vector2 Orbit { get; } = new()
        {
            Name = "Orbit",
            Bindings =
            [
                new InputBindingSpec(
                    Handle("Mouse and Keyboard",
                        "MouseDelta"),
                    [
                        Handle("Mouse and Keyboard",
                            "MouseMiddle")
                    ],
                    [
                        new ScaleVector2(0.25f)
                    ]),

                new InputBindingSpec(
                    Handle("Xbox Controller",
                        "LeftStick"),
                    [
                    ],
                    [
                        new DeadzoneVector2(0.15f),
                        new RateVector2(120.0f)
                    ]),
            ],
            Processors =
            [
            ],
            Triggers =
            [
            ],
        };

        public InputAction_Vector2 Pan { get; } = new()
        {
            Name = "Pan",
            Bindings =
            [
                new InputBindingSpec(
                    Handle("Mouse and Keyboard",
                        "MouseDelta"),
                    [
                        Handle("Mouse and Keyboard",
                            "MouseMiddle"),
                        Handle("Mouse and Keyboard",
                            "ShiftLeft")
                    ],
                    [
                    ]),

                new InputBindingSpec(
                    Handle("Mouse and Keyboard",
                        "MouseDelta"),
                    [
                        Handle("Mouse and Keyboard",
                            "MouseMiddle"),
                        Handle("Mouse and Keyboard",
                            "ShiftRight")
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

        public InputAction_Float Zoom { get; } = new()
        {
            Name = "Zoom",
            Bindings =
            [
                new InputBindingSpec(
                    Handle("Mouse and Keyboard",
                        "MouseWheel"),
                    [
                    ],
                    [
                        new ScaleFloat(0.15f)
                    ]),

                new InputBindingSpec(
                    Handle("Xbox Controller",
                        "RightStick"),
                    [
                    ],
                    [
                        new DeadzoneVector2(0.15f),
                        new SwizzleY(),
                        new RateFloat(1.5f)
                    ]),
            ],
            Processors =
            [
            ],
            Triggers =
            [
            ],
        };

        public InputAction_Bool Shift { get; } = new()
        {
            Name = "Shift",
            Bindings =
            [
                new InputBindingSpec(Handle("Mouse and Keyboard",
                        "ShiftLeft"),
                    [
                    ],
                    [
                    ]),

                new InputBindingSpec(Handle("Mouse and Keyboard",
                        "ShiftRight"),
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

        public ViewportContext()
        {
            Context = new InputContext
            {
                Name = "Viewport",
                Enabled = true,
                Actions = [Focus, Orbit, Pan, Zoom, Shift],
            };
        }

        private static InputValueHandle Handle(string device, string control) => new(device, control);
    }
}
