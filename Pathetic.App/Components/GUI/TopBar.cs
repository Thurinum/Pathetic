using ImGuiNET;
using Pathetic.SceneGraph.Components;

namespace Pathetic.App.Components.GUI;

public sealed class TopBar : Component
{
    protected override void GUI()
    {
        if (ImGui.BeginMainMenuBar())
        {
            string fps = $"{ImGui.GetIO().Framerate:F1} FPS";
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(fps).X);
            ImGui.TextUnformatted(fps);

            ImGui.EndMainMenuBar();
        }
    }
}
