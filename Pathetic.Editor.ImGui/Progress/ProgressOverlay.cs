using System.Numerics;
using ImGuiNET;
using Pathetic.Editor.Progress;
using static ImGuiNET.ImGui;

namespace Pathetic.Editor.ImGui.Progress;

public sealed class ProgressOverlay(SlowTaskService tasks)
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

    public void Draw()
    {
        int count = tasks.Tasks.Count;
        if (count == 0)
            return;

        float height = count * BarHeight + (count - 1) * BarSpacing;
        ImGuiViewportPtr viewport = GetMainViewport();

        Vector2 position = viewport.WorkPos with { Y = viewport.WorkPos.Y + viewport.WorkSize.Y - height };
        Vector2 size = viewport.WorkSize with { Y = height };

        SetNextWindowPos(position);
        SetNextWindowSize(size);

        PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
        PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.Zero);
        PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(0, BarSpacing));
        PushStyleColor(ImGuiCol.WindowBg, new Vector4(0, 0, 0, 0));

        if (Begin("##Progress", OverlayFlags))
        {
            Vector2 barSize = new(GetContentRegionAvail().X, BarHeight);
            ImDrawListPtr draw = GetWindowDrawList();

            // imgui's progress bar draws a moving label right of the fill for some fucking reason
            // it's unreadable so we draw our own
            uint trackColor = GetColorU32(ImGuiCol.FrameBg);
            uint fillColor = GetColorU32(BarColor);
            uint textColor = GetColorU32(ImGuiCol.Text);
            uint shadowColor = GetColorU32(BarTextShadowColor);

            foreach (SlowTask task in tasks.Tasks)
            {
                Vector2 barPos = GetCursorScreenPos();
                Vector2 barEnd = barPos + barSize;

                draw.AddRectFilled(barPos, barEnd, trackColor);

                if (task.Value01 > 0f)
                    draw.AddRectFilled(barPos, barEnd with { X = barPos.X + barSize.X * task.Value01 }, fillColor);

                Vector2 textSize = CalcTextSize(task.Label);
                Vector2 textPos = new(
                    MathF.Floor(barPos.X + (barSize.X - textSize.X) * 0.5f),
                    MathF.Floor(barPos.Y + (barSize.Y - textSize.Y) * 0.5f));

                draw.AddText(textPos + Vector2.One, shadowColor, task.Label);
                draw.AddText(textPos, textColor, task.Label);

                Dummy(barSize);
            }
        }

        End();

        PopStyleColor();
        PopStyleVar(5);
    }
}
