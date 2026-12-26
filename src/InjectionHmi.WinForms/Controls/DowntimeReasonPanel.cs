using InjectionHmi.Core.Downtime;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Duruş sebebi girişi: sebep bekleyen duruşu gösterir ve sebepleri büyük düğmelerle sunar.
/// Sebebi girilmemiş duruşta başlık ve kart çerçevesi mor (anormal, alarm değil) olur.
/// </summary>
internal sealed class DowntimeReasonPanel : CardPanel
{
    private const int ButtonColumns = 2;
    private const int TitleHeight = 34;
    private const int TargetHeight = 28;
    private const int MessageHeight = 26;

    private readonly Label _titleLabel = new();
    private readonly Label _targetLabel = new();
    private readonly Label _messageLabel = new();
    private readonly TableLayoutPanel _buttonGrid = new();
    private readonly List<HmiButton> _reasonButtons = [];

    private DowntimeSummary? _target;
    private bool _isBusy;

    public DowntimeReasonPanel()
    {
        ConfigureLabel(_titleLabel, HmiTheme.StationTitleFont, TitleHeight);
        ConfigureLabel(_targetLabel, HmiTheme.StationTextFont, TargetHeight);
        ConfigureLabel(_messageLabel, HmiTheme.CaptionBoldFont, MessageHeight);
        _messageLabel.Dock = DockStyle.Bottom;

        _buttonGrid.Dock = DockStyle.Fill;
        _buttonGrid.ColumnCount = ButtonColumns;

        for (int column = 0; column < ButtonColumns; column++)
        {
            _buttonGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / ButtonColumns));
        }

        // Dock sırası: sonra eklenen dışta yerleşir. Yukarıdan aşağı başlık, hedef duruş, düğmeler, mesaj.
        Controls.Add(_buttonGrid);
        Controls.Add(_messageLabel);
        Controls.Add(_targetLabel);
        Controls.Add(_titleLabel);

        ShowTarget(null, default);
    }

    /// <summary>Kullanıcı bir sebep seçti; argüman duruş sebebinin Id'sidir.</summary>
    public event EventHandler<ReasonSelectedEventArgs>? ReasonSelected;

    public void SetReasons(IReadOnlyList<DowntimeReasonSummary> reasons)
    {
        ArgumentNullException.ThrowIfNull(reasons);

        if (_reasonButtons.Count == reasons.Count)
        {
            return;
        }

        _buttonGrid.SuspendLayout();
        _buttonGrid.Controls.Clear();
        _buttonGrid.RowStyles.Clear();

        foreach (HmiButton oldButton in _reasonButtons)
        {
            oldButton.Dispose();
        }

        _reasonButtons.Clear();

        int rowCount = (reasons.Count + ButtonColumns - 1) / ButtonColumns;
        _buttonGrid.RowCount = Math.Max(1, rowCount);

        for (int row = 0; row < rowCount; row++)
        {
            _buttonGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / rowCount));
        }

        foreach (DowntimeReasonSummary reason in reasons)
        {
            var button = new HmiButton
            {
                Text = UiText.DescribeDowntimeReason(reason.Name, reason.IsPlanned),
                Tag = reason.Id,
            };

            int reasonId = reason.Id;
            button.Click += (_, _) => OnReasonClicked(reasonId);

            _reasonButtons.Add(button);
            _buttonGrid.Controls.Add(button);
        }

        _buttonGrid.ResumeLayout();
        UpdateButtons();
    }

    /// <summary>Sebep atanacak duruşu gösterir; null ise düğmeler pasif olur.</summary>
    public void ShowTarget(DowntimeSummary? target, DateTime nowUtc)
    {
        _target = target;
        bool needsReason = target is { HasReason: false };

        _titleLabel.ForeColor = needsReason ? HmiTheme.Abnormal : HmiTheme.TextPrimary;
        BorderColor = needsReason ? HmiTheme.Abnormal : HmiTheme.Border;
        BorderWidth = needsReason ? 2F : 1F;
        Invalidate();
        _titleLabel.Text = target switch
        {
            null => UiText.NoDowntimeWaiting,
            { IsOpen: true, HasReason: false } => UiText.SelectReasonForOpenDowntime,
            { IsOpen: true } => UiText.OpenDowntimeTitle,
            _ => UiText.SelectReasonForPastDowntime,
        };

        _targetLabel.Text = target is null ? string.Empty : DescribeTarget(target, nowUtc);
        UpdateButtons();
    }

    public void SetBusy(bool isBusy)
    {
        _isBusy = isBusy;
        UpdateButtons();
    }

    public void ShowMessage(string message, bool isError)
    {
        _messageLabel.Text = message;
        _messageLabel.ForeColor = isError ? HmiTheme.Abnormal : HmiTheme.TextSecondary;
    }

    private static string DescribeTarget(DowntimeSummary target, DateTime nowUtc)
    {
        string duration = UiText.DescribeDuration(target.GetDuration(nowUtc));
        string timeRange = UiText.TimeRange(
            ValueFormatter.FormatShortLocalTime(target.StartedAt),
            target.EndedAt is { } endedAt ? ValueFormatter.FormatShortLocalTime(endedAt) : null);

        return target.ReasonName is { } reasonName
            ? UiText.DowntimeWithReason(timeRange, duration, reasonName)
            : UiText.DowntimeWithoutReason(timeRange, duration);
    }

    private static void ConfigureLabel(Label label, Font font, int height)
    {
        label.Dock = DockStyle.Top;
        label.Height = height;
        label.Font = font;
        label.ForeColor = HmiTheme.TextPrimary;
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.AutoEllipsis = true;
    }

    private void OnReasonClicked(int reasonId)
    {
        if (_target is null || _isBusy)
        {
            return;
        }

        ReasonSelected?.Invoke(this, new ReasonSelectedEventArgs(_target.Id, reasonId));
    }

    private void UpdateButtons()
    {
        bool isEnabled = _target is not null && !_isBusy;

        foreach (HmiButton button in _reasonButtons)
        {
            button.Enabled = isEnabled;
        }
    }
}

internal sealed class ReasonSelectedEventArgs(long downtimeEventId, int reasonId) : EventArgs
{
    public long DowntimeEventId { get; } = downtimeEventId;

    public int ReasonId { get; } = reasonId;
}
