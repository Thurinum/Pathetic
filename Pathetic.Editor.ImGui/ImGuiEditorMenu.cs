using static ImGuiNET.ImGui;

namespace Pathetic.Editor.ImGui;

public sealed class ImGuiEditorMenu(EditorMenu menu)
{
    public void Draw()
    {
        if (!BeginMainMenuBar())
            return;

        foreach (IGrouping<string, string> group in menu.Paths.GroupBy(Parent))
        {
            if (!BeginMenu(group.Key))
                continue;

            foreach (string path in group)
            {
                if (MenuItem(Leaf(path), null, menu.IsOpen(path)))
                    menu.Toggle(path);
            }

            EndMenu();
        }

        string fps = $"{GetIO().Framerate:F1} FPS";
        SetCursorPosX(GetCursorPosX() + GetContentRegionAvail().X - CalcTextSize(fps).X);
        TextUnformatted(fps);

        EndMainMenuBar();
    }

    private static string Parent(string path)
    {
        int separator = path.LastIndexOf('/');
        return separator < 0 ? path : path[..separator];
    }

    private static string Leaf(string path)
    {
        int separator = path.LastIndexOf('/');
        return separator < 0 ? path : path[(separator + 1)..];
    }
}
