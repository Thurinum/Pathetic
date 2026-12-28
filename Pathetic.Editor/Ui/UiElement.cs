using System.Numerics;

namespace Pathetic.Editor.Ui;

public abstract class UiElement
{
    public string? Tooltip { get; internal set; }
}

public sealed class TextElement(string text, bool disabled) : UiElement
{
    public string Text { get; } = text;

    public bool Disabled { get; } = disabled;
}

public sealed class CheckboxElement(string label, Func<bool> get, Action<bool> set) : UiElement
{
    public string Label { get; } = label;

    public Func<bool> Get { get; } = get;

    public Action<bool> Set { get; } = set;
}

public sealed class SliderFloatElement(string label, Func<float> get, Action<float> set, float min, float max) : UiElement
{
    public string Label { get; } = label;

    public Func<float> Get { get; } = get;

    public Action<float> Set { get; } = set;

    public float Min { get; } = min;

    public float Max { get; } = max;
}

public sealed class DragFloat3Element(string label, Func<Vector3> get, Action<Vector3> set, float speed) : UiElement
{
    public string Label { get; } = label;

    public Func<Vector3> Get { get; } = get;

    public Action<Vector3> Set { get; } = set;

    public float Speed { get; } = speed;
}

public sealed class DragIntElement(
    string label,
    Func<int> get,
    Action<int> set,
    float speed,
    int min,
    int max,
    Func<int, string>? format) : UiElement
{
    public string Label { get; } = label;

    public Func<int> Get { get; } = get;

    public Action<int> Set { get; } = set;

    public float Speed { get; } = speed;

    public int Min { get; } = min;

    public int Max { get; } = max;

    public Func<int, string>? Format { get; } = format;
}

public sealed class ComboElement(
    string label,
    IReadOnlyList<string> options,
    Func<int> get,
    Action<int> set) : UiElement
{
    public string Label { get; } = label;

    public IReadOnlyList<string> Options { get; } = options;

    public Func<int> Get { get; } = get;

    public Action<int> Set { get; } = set;
}

public sealed class ListBoxElement(
    string label,
    IReadOnlyList<string> items,
    Func<int> get,
    Action<int> set) : UiElement
{
    public string Label { get; } = label;

    public IReadOnlyList<string> Items { get; } = items;

    public Func<int> Get { get; } = get;

    public Action<int> Set { get; } = set;
}

public sealed class InputTextElement(
    string label,
    Func<string> get,
    Action<string> set,
    string? hint,
    uint maxLength) : UiElement
{
    public string Label { get; } = label;

    public Func<string> Get { get; } = get;

    public Action<string> Set { get; } = set;

    public string? Hint { get; } = hint;

    public uint MaxLength { get; } = maxLength;
}

public sealed class PlotLinesElement(
    string label,
    float[] values,
    float max,
    string? overlay,
    float height) : UiElement
{
    public string Label { get; } = label;

    public float[] Values { get; } = values;

    public float Max { get; } = max;

    public string? Overlay { get; } = overlay;

    public float Height { get; } = height;
}

public sealed class TabBarElement(string id, IReadOnlyList<TabElement> tabs) : UiElement
{
    public string Id { get; } = id;

    public IReadOnlyList<TabElement> Tabs { get; } = tabs;
}

public sealed class TabElement(string title, IReadOnlyList<UiElement> content)
{
    public string Title { get; } = title;

    public IReadOnlyList<UiElement> Content { get; } = content;
}

public sealed class CollapsibleElement(string title, bool defaultOpen, IReadOnlyList<UiElement> content) : UiElement
{
    public string Title { get; } = title;

    public bool DefaultOpen { get; } = defaultOpen;

    public IReadOnlyList<UiElement> Content { get; } = content;
}

public sealed class TableElement(
    string id,
    IReadOnlyList<TableColumn> columns,
    IReadOnlyList<IReadOnlyList<UiCell>> rows) : UiElement
{
    public string Id { get; } = id;

    public IReadOnlyList<TableColumn> Columns { get; } = columns;

    public IReadOnlyList<IReadOnlyList<UiCell>> Rows { get; } = rows;
}

public sealed record TableColumn(string Header, float Weight);

public abstract record UiCell
{
    public static UiCell Text(string text) => new TextCell(text);

    public static UiCell Progress(float value01, string? overlay = null) => new ProgressCell(value01, overlay);
}

public sealed record TextCell(string Value) : UiCell;

public sealed record ProgressCell(float Value01, string? Overlay) : UiCell;
