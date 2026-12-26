using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.WinForms.Theme;
using ScottPlot.WinForms;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Bir tag'in son dakikalardaki trendi: kademeli çizgi, sınırlar kesikli, hedef düz çizgi.
/// ScottPlot yalnızca bu sınıfta kullanılır; kütüphane değişirse yalnızca burası etkilenir.
/// </summary>
internal sealed class TrendChart : UserControl
{
    private const float TrendLineWidth = 1.5F;
    private const float ReferenceLineWidth = 1F;

    private readonly FormsPlot _formsPlot = new() { Dock = DockStyle.Fill };
    private IReadOnlyList<TagValue> _history = [];

    public TrendChart()
    {
        BackColor = HmiTheme.Surface;
        Controls.Add(_formsPlot);

        ScottPlot.Plot plot = _formsPlot.Plot;
        plot.FigureBackground.Color = ToPlotColor(HmiTheme.Surface);
        plot.DataBackground.Color = ToPlotColor(HmiTheme.Surface);
        plot.Axes.Color(ToPlotColor(HmiTheme.TextSecondary));
        plot.Grid.MajorLineColor = ToPlotColor(HmiTheme.TrendGrid);
        plot.Axes.DateTimeTicksBottom();
    }

    /// <summary>Veritabanından okunan geçmiş. Bir sonraki çizimde kullanılır.</summary>
    public void SetHistory(IReadOnlyList<TagValue> history)
    {
        ArgumentNullException.ThrowIfNull(history);
        _history = history;
    }

    /// <summary>
    /// Geçmişi ve anlık değeri, şimdiden geriye doğru verilen pencere içinde çizer.
    /// Kalitesi Good olmayan değerler trende eklenmez.
    /// </summary>
    public void Render(TagSnapshot? tag, DateTime nowUtc, TimeSpan window)
    {
        ScottPlot.Plot plot = _formsPlot.Plot;
        plot.Clear();

        List<TagValue> points = _history.Where(point => point.IsGood).ToList();

        if (tag?.Value is { IsGood: true } currentValue)
        {
            points.Add(currentValue);
        }

        if (points.Count > 0)
        {
            double[] xs = points.Select(point => point.SourceTimestamp.ToLocalTime().ToOADate()).ToArray();
            double[] ys = points.Select(point => point.Value).ToArray();

            var trendLine = plot.Add.Scatter(xs, ys);
            trendLine.ConnectStyle = ScottPlot.ConnectStyle.StepHorizontal;
            trendLine.MarkerSize = 0;
            trendLine.LineWidth = TrendLineWidth;
            trendLine.Color = ToPlotColor(HmiTheme.GaugePointer);
        }

        if (tag?.Limits is { } limits)
        {
            AddReferenceLine(plot, limits.LowLimit, ScottPlot.LinePattern.Dashed);
            AddReferenceLine(plot, limits.HighLimit, ScottPlot.LinePattern.Dashed);
            AddReferenceLine(plot, limits.Target, ScottPlot.LinePattern.Solid);
        }

        plot.Axes.AutoScale();
        plot.Axes.SetLimitsX(
            (nowUtc - window).ToLocalTime().ToOADate(),
            nowUtc.ToLocalTime().ToOADate());

        _formsPlot.Refresh();
    }

    private static void AddReferenceLine(ScottPlot.Plot plot, double? value, ScottPlot.LinePattern pattern)
    {
        if (value is null)
        {
            return;
        }

        var line = plot.Add.HorizontalLine(value.Value);
        line.Color = ToPlotColor(HmiTheme.GaugeTarget);
        line.LineWidth = ReferenceLineWidth;
        line.LinePattern = pattern;
    }

    private static ScottPlot.Color ToPlotColor(Color color) => new(color.R, color.G, color.B);
}
