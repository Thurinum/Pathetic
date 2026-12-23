using ImGuiNET;

namespace Pathetic.App.Editor;

public sealed class SelectionEditor : Pathetic.EditorHost.Editor<SelectionTool>
{
    private const string WindowTitle = "Selections";

    private int _selectedItem;

    public override string MenuPath => "View/Selection";

    public override void Draw()
    {
        if (Target is null)
            return;

        string[] names = [.. Target.Selections.Select(selection => selection.Set.OwnerOf(selection.Handle)?.GetType().Name ?? "Unknown")];

        if (ImGui.Begin(WindowTitle))
            ImGui.ListBox("Selections", ref _selectedItem, names, names.Length);

        ImGui.End();
    }
}
