#if PROFILING
using System.Numerics;
using Pathetic.Editor.Ui;
using Pathetic.Profiling.Statistics;

namespace Pathetic.Editor.Editors;

public sealed class ProfilerEditor(ProfilerStats stats, ShaderCounterStats shaderCounters) : Editor<ProfilerStats>
{
    private const float GraphHeight = 60f;
    private const uint SearchMaxLength = 128;

    private static readonly TimeSpan RefreshEvery = TimeSpan.FromMilliseconds(250);
    private static readonly Vector2 DefaultWindowSize = new(680, 720);
    private static readonly Vector2 MinimumWindowSize = new(460, 240);
    private const float WindowMargin = 10f;
    private static readonly TableColumn[] SpanColumns =
    [
        new("span", 3f),
        new("mean ms", 1f),
        new("max ms", 1f),
        new("calls/frame", 1f),
        new("ms/frame", 1f),
        new("share of frame", 2f),
    ];
    private static readonly TableColumn[] CounterColumns = [new("counter", 2f), new("value", 1f)];
    private static readonly TableColumn[] StateColumns = [new("span", 2f), new("tag", 2f), new("value", 1f)];
    private static readonly TableColumn[] EventColumns = [new("event", 3f), new("last ms", 1f)];

    private ProfilerSnapshot _snapshot = stats.Snapshot();
    private IReadOnlyList<ShaderCounterRow> _counters = [];
    private long _refreshedAt;
    private string _search = string.Empty;

    public override string MenuPath => "Debug/Profiler";

    public override EditorWindowOptions WindowOptions => new()
    {
        DefaultSize = DefaultWindowSize,
        MinSize = MinimumWindowSize,
        Placement = EditorWindowPlacement.TopRight,
        Margin = WindowMargin,
    };

    public override void Build(EditorUi ui)
    {
        Refresh();

        ui.Text($"{_snapshot.Fps:F1} fps   frame {_snapshot.FrameMeanMs:F2} ms");
        DrawFrameGraph(ui);

        ui.InputText("##search", () => _search, value => _search = value, hint: "Search", maxLength: SearchMaxLength);

        ui.TabBar("##profilerTabs", tabs =>
        {
            tabs.Tab("Timings", tab =>
            {
                DrawSpans(tab, "GPU passes", _snapshot.Spans.Where(span => span.IsGpu && Matches(span.Name)));
                DrawSpans(tab, "CPU spans", _snapshot.Spans.Where(span => !span.IsGpu && Matches(span.Name)));
                DrawEvents(tab);
            });
            tabs.Tab("Counters", DrawCounters);
            tabs.Tab("State", DrawState);
        });
    }

    private void Refresh()
    {
        if (TimeProvider.System.GetElapsedTime(_refreshedAt) < RefreshEvery)
            return;

        _snapshot = stats.Snapshot();
        _counters = shaderCounters.Rows();
        _refreshedAt = TimeProvider.System.GetTimestamp();
    }

    private bool Matches(string text) => _search.Length == 0 || text.Contains(_search, StringComparison.OrdinalIgnoreCase);

    private void DrawFrameGraph(EditorUi ui)
    {
        float[] history = _snapshot.FrameHistoryMs;
        if (history.Length == 0)
            return;

        float max = history.Max();
        ui.PlotLines("##frames", history, max, $"max {max:F1} ms", GraphHeight);
    }

    private void DrawCounters(EditorUi ui)
    {
        if (_counters.Count == 0)
        {
            ui.TextDisabled("No shader counters yet.");
            return;
        }

        List<IReadOnlyList<UiCell>> rows = [.. _counters
            .Where(row => Matches(row.Name))
            .Select(row => (IReadOnlyList<UiCell>)[UiCell.Text(row.Name), UiCell.Text(row.Value)])];

        ui.Table("counters", CounterColumns, rows);
    }

    private void DrawState(EditorUi ui)
    {
        List<IReadOnlyList<UiCell>> rows = [];

        foreach (SpanStats span in _snapshot.Spans.Where(span => span.Tags.Count > 0))
        {
            foreach (SpanTag tag in span.Tags.Where(tag => Matches(span.Name) || Matches(tag.Key)))
            {
                rows.Add([UiCell.Text(span.Name), UiCell.Text(tag.Key), UiCell.Text(tag.Value)]);
            }
        }

        ui.Table("state", StateColumns, rows);
    }

    private void DrawSpans(EditorUi ui, string title, IEnumerable<SpanStats> spans)
    {
        List<IReadOnlyList<UiCell>> rows = [];

        foreach (SpanStats span in spans)
        {
            rows.Add(
            [
                UiCell.Text(span.Name),
                UiCell.Text($"{span.MeanMs:F3}"),
                UiCell.Text($"{span.MaxMs:F3}"),
                UiCell.Text($"{span.CallsPerFrame:F1}"),
                UiCell.Text($"{span.TotalMsPerFrame:F3}"),
                ShareCell(span.TotalMsPerFrame),
            ]);
        }

        ui.Collapsible(title, defaultOpen: true, body => body.Table(title, SpanColumns, rows));
    }

    private UiCell ShareCell(double msPerFrame)
    {
        float share = _snapshot.FrameMeanMs > 0 ? (float)Math.Min(msPerFrame / _snapshot.FrameMeanMs, 1) : 0f;
        return UiCell.Progress(share, $"{share:P0}");
    }

    private void DrawEvents(EditorUi ui)
    {
        SpanStats[] events = [.. _snapshot.Events.Where(span => Matches(span.Name))];
        if (events.Length == 0)
            return;

        List<IReadOnlyList<UiCell>> rows = [.. events
            .Select(span => (IReadOnlyList<UiCell>)[UiCell.Text(span.Name), UiCell.Text($"{span.LastMs:F2}")])];

        ui.Collapsible("Events", defaultOpen: true, body => body.Table("events", EventColumns, rows));
    }
}
#endif
