using System.Numerics;

namespace Pathetic.Editor.Ui;

public sealed class EditorUi
{
    private readonly List<UiElement> _elements = [];
    private UiElement? _last;

    public IReadOnlyList<UiElement> Elements => _elements;

    public void Text(string text) => Add(new TextElement(text, disabled: false));

    public void TextDisabled(string text) => Add(new TextElement(text, disabled: true));

    public void Tooltip(string text)
    {
        if (_last is not null)
            _last.Tooltip = text;
    }

    public void Checkbox(string label, Func<bool> get, Action<bool> set) =>
        Add(new CheckboxElement(label, get, set));

    public void SliderFloat(string label, Func<float> get, Action<float> set, float min, float max) =>
        Add(new SliderFloatElement(label, get, set, min, max));

    public void DragFloat3(string label, Func<Vector3> get, Action<Vector3> set, float speed = 1f) =>
        Add(new DragFloat3Element(label, get, set, speed));

    public void DragInt(
        string label,
        Func<int> get,
        Action<int> set,
        float speed = 1f,
        int min = 0,
        int max = 0,
        Func<int, string>? format = null) =>
        Add(new DragIntElement(label, get, set, speed, min, max, format));

    public void Combo(string label, IReadOnlyList<string> options, Func<int> get, Action<int> set) =>
        Add(new ComboElement(label, options, get, set));

    public void ListBox(string label, IReadOnlyList<string> items, Func<int> get, Action<int> set) =>
        Add(new ListBoxElement(label, items, get, set));

    public void InputText(
        string label,
        Func<string> get,
        Action<string> set,
        string? hint = null,
        uint maxLength = 256) =>
        Add(new InputTextElement(label, get, set, hint, maxLength));

    public void PlotLines(string label, float[] values, float max, string? overlay, float height) =>
        Add(new PlotLinesElement(label, values, max, overlay, height));

    public void TabBar(string id, Action<TabBarBuilder> build)
    {
        TabBarBuilder builder = new();
        build(builder);
        Add(new TabBarElement(id, builder.Tabs));
    }

    public void Collapsible(string title, bool defaultOpen, Action<EditorUi> build)
    {
        EditorUi content = new();
        build(content);
        Add(new CollapsibleElement(title, defaultOpen, content.Elements));
    }

    public void Table(string id, IReadOnlyList<TableColumn> columns, IEnumerable<IReadOnlyList<UiCell>> rows) =>
        Add(new TableElement(id, columns, [.. rows]));

    private void Add(UiElement element)
    {
        _elements.Add(element);
        _last = element;
    }
}

public sealed class TabBarBuilder
{
    internal List<TabElement> Tabs { get; } = [];

    public void Tab(string title, Action<EditorUi> build)
    {
        EditorUi content = new();
        build(content);
        Tabs.Add(new TabElement(title, content.Elements));
    }
}
