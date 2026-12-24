using ImGuiNET;
using NeoVeldrid;

namespace Pathetic.Renderer;

public sealed class ImGuiHost(RenderWindow window) : IDisposable
{
    private ImGuiRenderer? _imgui;
    private bool _disposed;

    public bool IsHeadless => window.IsHeadless;
    public bool WantsCaptureMouse => _imgui is not null && ImGui.GetIO().WantCaptureMouse;

    public void Initialize()
    {
        if (window.IsHeadless)
            return;

        var device = window.Device;

        _imgui = new ImGuiRenderer(
            device,
            device.MainSwapchain.Framebuffer.OutputDescription,
            window.Width,
            window.Height,
            autoInit: false);

        ImGui.GetIO().ConfigFlags |= ImGuiConfigFlags.DockingEnable;
        _imgui.Initialize();

        window.Resized += OnWindowResized;
    }

    public void Begin(float deltaTime, InputSnapshot input)
    {
        if (window.IsHeadless)
            return;

        _imgui!.Update(deltaTime, input);
        ImGui.DockSpaceOverViewport(dockspace_id: 0, ImGui.GetMainViewport(), ImGuiDockNodeFlags.PassthruCentralNode | ImGuiDockNodeFlags.NoDockingOverCentralNode);
    }

    [Profile]
    public void End()
    {
        if (window.IsHeadless)
            return;

        _imgui!.Render(window.Device, window.CommandList);
    }

    private void OnWindowResized()
    {
        _imgui?.WindowResized((int)window.FramebufferWidth, (int)window.FramebufferHeight);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        _imgui?.Dispose();
    }
}
