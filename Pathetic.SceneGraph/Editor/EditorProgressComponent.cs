
using System.Numerics;
using ImGuiNET;
using Pathetic.SceneGraph.Components;

namespace Pathetic.SceneGraph.Editor;

public sealed class EditorProgressComponent(SlowTaskService progressService) : Component
{
    private const float BarHeight = 20f;
    private const float BarSpacing = 2f;

    private static readonly Vector4 BarColor = new(0.16f, 0.45f, 0.85f, 1f);
    private static readonly Vector4 BarTextShadowColor = new(0f, 0f, 0f, 0.8f);

    private const ImGuiWindowFlags OverlayFlags =
        ImGuiWindowFlags.NoTitleBar |
        ImGuiWindowFlags.NoResize |
        ImGuiWindowFlags.NoMove |
        ImGuiWindowFlags.NoScrollbar |
        ImGuiWindowFlags.NoScrollWithMouse |
        ImGuiWindowFlags.NoSavedSettings |
        ImGuiWindowFlags.NoCollapse |
        ImGuiWindowFlags.NoDocking |
        ImGuiWindowFlags.NoBringToFrontOnFocus |
        ImGuiWindowFlags.NoInputs;

    protected override void Update(float deltaTime)
    {
        progressService.UpdateTasks();
    }

    protected override void GUI()
    {
        int count = progressService.Tasks.Count;
        if (count == 0)
            return;

        float height = count * BarHeight + (count - 1) * BarSpacing;
        ImGuiViewportPtr viewport = ImGui.GetMainViewport();

        Vector2 position = viewport.WorkPos with { Y = viewport.WorkPos.Y + viewport.WorkSize.Y - height };
        Vector2 size = viewport.WorkSize with { Y = height };

        ImGui.SetNextWindowPos(position);
        ImGui.SetNextWindowSize(size);

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(0, BarSpacing));
        ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(0, 0, 0, 0));

        if (ImGui.Begin("##Progress", OverlayFlags))
        {
            Vector2 barSize = new(ImGui.GetContentRegionAvail().X, BarHeight);
            ImDrawListPtr draw = ImGui.GetWindowDrawList();

            // imgui's progress bar draws a moving label right of the fill for some fucking reason
            // it's unreadable so we draw our own 
            uint trackColor = ImGui.GetColorU32(ImGuiCol.FrameBg);
            uint fillColor = ImGui.GetColorU32(BarColor);
            uint textColor = ImGui.GetColorU32(ImGuiCol.Text);
            uint shadowColor = ImGui.GetColorU32(BarTextShadowColor);

            foreach (SlowTask task in progressService.Tasks)
            {
                Vector2 barPos = ImGui.GetCursorScreenPos();
                Vector2 barEnd = barPos + barSize;

                draw.AddRectFilled(barPos, barEnd, trackColor);

                if (task.Value01 > 0f)
                    draw.AddRectFilled(barPos, barEnd with { X = barPos.X + barSize.X * task.Value01 }, fillColor);

                Vector2 textSize = ImGui.CalcTextSize(task.Label);
                Vector2 textPos = new(
                    MathF.Floor(barPos.X + (barSize.X - textSize.X) * 0.5f),
                    MathF.Floor(barPos.Y + (barSize.Y - textSize.Y) * 0.5f));

                draw.AddText(textPos + Vector2.One, shadowColor, task.Label);
                draw.AddText(textPos, textColor, task.Label);

                ImGui.Dummy(barSize);
            }
        }

        ImGui.End();

        ImGui.PopStyleColor();
        ImGui.PopStyleVar(5);
    }
}