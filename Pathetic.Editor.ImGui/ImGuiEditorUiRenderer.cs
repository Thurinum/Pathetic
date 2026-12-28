using System.Numerics;
using ImGuiNET;
using Pathetic.Editor.Ui;
using static ImGuiNET.ImGui;

namespace Pathetic.Editor.ImGui;

public sealed class ImGuiEditorUiRenderer
{
    public void ApplyWindowOptions(EditorWindowOptions options)
    {
        if (options.DefaultSize is { } size)
            SetNextWindowSize(size, ImGuiCond.FirstUseEver);

        if (options.MinSize is { } min)
            SetNextWindowSizeConstraints(min, new Vector2(float.MaxValue));

        if (options.Placement == EditorWindowPlacement.TopRight)
        {
            Vector2 defaultSize = options.DefaultSize ?? Vector2.Zero;
            SetNextWindowPos(new Vector2(GetIO().DisplaySize.X - defaultSize.X - options.Margin, options.Margin), ImGuiCond.FirstUseEver);
        }
    }

    public void Render(EditorUi ui) => RenderElements(ui.Elements);

    private static void RenderElements(IReadOnlyList<UiElement> elements)
    {
        foreach (UiElement element in elements)
            RenderElement(element);
    }

    private static void RenderElement(UiElement element)
    {
        switch (element)
        {
            case TextElement text:
                if (text.Disabled)
                    TextDisabled(text.Text);
                else
                    TextUnformatted(text.Text);
                break;

            case CheckboxElement checkbox:
                bool checkedValue = checkbox.Get();
                if (Checkbox(checkbox.Label, ref checkedValue))
                    checkbox.Set(checkedValue);
                break;

            case SliderFloatElement slider:
                float sliderValue = slider.Get();
                if (SliderFloat(slider.Label, ref sliderValue, slider.Min, slider.Max))
                    slider.Set(sliderValue);
                break;

            case DragFloat3Element dragFloat3:
                Vector3 vector = dragFloat3.Get();
                if (DragFloat3(dragFloat3.Label, ref vector, dragFloat3.Speed))
                    dragFloat3.Set(vector);
                break;

            case DragIntElement dragInt:
                int intValue = dragInt.Get();
                string format = dragInt.Format?.Invoke(intValue) ?? "%d";
                if (DragInt(dragInt.Label, ref intValue, dragInt.Speed, dragInt.Min, dragInt.Max, format))
                    dragInt.Set(intValue);
                break;

            case ComboElement combo:
                string[] options = [.. combo.Options];
                int selected = combo.Get();
                if (options.Length > 0 && Combo(combo.Label, ref selected, options, options.Length))
                    combo.Set(selected);
                break;

            case ListBoxElement listBox:
                string[] items = [.. listBox.Items];
                int selectedItem = listBox.Get();
                if (ListBox(listBox.Label, ref selectedItem, items, items.Length))
                    listBox.Set(selectedItem);
                break;

            case InputTextElement inputText:
                string input = inputText.Get();
                if (InputTextWithHint(inputText.Label, inputText.Hint ?? string.Empty, ref input, inputText.MaxLength))
                    inputText.Set(input);
                break;

            case PlotLinesElement plot:
                float[] values = plot.Values;
                if (values.Length > 0)
                    PlotLines(plot.Label, ref values[0], values.Length, 0, plot.Overlay, 0f, plot.Max, new Vector2(-1, plot.Height));
                break;

            case TabBarElement tabBar:
                RenderTabBar(tabBar);
                break;

            case CollapsibleElement collapsible:
                ImGuiTreeNodeFlags flags = collapsible.DefaultOpen ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None;
                if (CollapsingHeader(collapsible.Title, flags))
                    RenderElements(collapsible.Content);
                break;

            case TableElement table:
                RenderTable(table);
                break;
        }

        if (element.Tooltip is { } tooltip && IsItemHovered())
            SetTooltip(tooltip);
    }

    private static void RenderTabBar(TabBarElement tabBar)
    {
        if (!BeginTabBar(tabBar.Id))
            return;

        foreach (TabElement tab in tabBar.Tabs)
        {
            if (!BeginTabItem(tab.Title))
                continue;

            RenderElements(tab.Content);
            EndTabItem();
        }

        EndTabBar();
    }

    private static void RenderTable(TableElement table)
    {
        if (!BeginTable(table.Id, table.Columns.Count, ImGuiTableFlags.RowBg | ImGuiTableFlags.Resizable))
            return;

        foreach (TableColumn column in table.Columns)
            TableSetupColumn(column.Header, ImGuiTableColumnFlags.WidthStretch, column.Weight);

        TableHeadersRow();

        foreach (IReadOnlyList<UiCell> row in table.Rows)
        {
            TableNextRow();

            foreach (UiCell cell in row)
            {
                TableNextColumn();

                switch (cell)
                {
                    case TextCell text:
                        TextUnformatted(text.Value);
                        break;

                    case ProgressCell progress:
                        ProgressBar(progress.Value01, new Vector2(-1, 0), progress.Overlay ?? string.Empty);
                        break;
                }
            }
        }

        EndTable();
    }
}
