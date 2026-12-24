using ImGuiNET;

namespace Pathetic.EditorHost;

public sealed class EditorMenu
{
    private readonly Dictionary<string, bool> _windows = [];

    public void Register(string path) => _windows.TryAdd(path, true);

    public bool IsOpen(string path) => _windows.TryGetValue(path, out bool open) && open;

    public void Draw()
    {
        if (!ImGui.BeginMainMenuBar())
            return;

        foreach (IGrouping<string, string> group in _windows.Keys.Order(StringComparer.Ordinal).GroupBy(Parent))
        {
            if (!ImGui.BeginMenu(group.Key))
                continue;

            foreach (string path in group)
            {
                if (ImGui.MenuItem(Leaf(path), null, _windows[path]))
                    _windows[path] = !_windows[path];
            }

            ImGui.EndMenu();
        }

        string fps = $"{ImGui.GetIO().Framerate:F1} FPS";
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(fps).X);
        ImGui.TextUnformatted(fps);

        ImGui.EndMainMenuBar();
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
