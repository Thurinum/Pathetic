namespace Pathetic.Editor;

public sealed class EditorMenu
{
    private readonly Dictionary<string, bool> _windows = [];

    public IReadOnlyList<string> Paths => [.. _windows.Keys.Order(StringComparer.Ordinal)];

    public void Register(string path) => _windows.TryAdd(path, true);

    public bool IsOpen(string path) => _windows.TryGetValue(path, out bool open) && open;

    public void SetOpen(string path, bool open) => _windows[path] = open;

    public void Toggle(string path) => _windows[path] = !IsOpen(path);
}
