using Pathetic.Editor.Ui;

namespace Pathetic.App.Editor;

public sealed class SelectionEditor : Pathetic.Editor.Editor<SelectionTool>
{
    private const string WindowTitle = "Selections";
    private const string ListLabel = "Selections";

    private int _selectedItem;

    public override string MenuPath => "View/Selection";

    public override string Title => WindowTitle;

    public override void Build(EditorUi ui)
    {
        if (Target is null)
            return;

        string[] names = [.. Target.Selections.Select(selection => selection.Owner?.Name ?? "Unknown")];

        ui.ListBox(ListLabel, names, () => _selectedItem, value => _selectedItem = value);
    }
}
