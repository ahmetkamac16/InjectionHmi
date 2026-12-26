using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Screens;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Navigation;

/// <summary>
/// Ekranın üstündeki gezinme çubuğu: solda bulunulan yer (Hat 1 › IMM01),
/// sağda her ekrandan erişilebilen alarm özeti düğmesi.
/// </summary>
internal sealed class NavigationBar : Panel
{
    private const int BarHeight = 46;
    private const int BarPadding = 7;
    private const int SegmentTopPadding = 8;
    private const int AlarmButtonWidth = 200;

    private readonly FlowLayoutPanel _breadcrumb = new();
    private readonly HmiButton _alarmSummaryButton = HmiButton.CreateCompact(string.Empty, AlarmButtonWidth);

    public NavigationBar()
    {
        Height = BarHeight;
        BackColor = HmiTheme.Background;
        Padding = new Padding(HmiTheme.SpacingLarge, BarPadding, HmiTheme.SpacingLarge, BarPadding);

        _breadcrumb.Dock = DockStyle.Fill;
        _breadcrumb.WrapContents = false;
        _breadcrumb.BackColor = HmiTheme.Background;

        _alarmSummaryButton.Dock = DockStyle.Right;
        _alarmSummaryButton.Margin = Padding.Empty;
        _alarmSummaryButton.Click += (_, _) => AlarmSummaryRequested?.Invoke(this, EventArgs.Empty);

        // Dock sırası: Fill olan yol çubuğu önce eklenir ki düğme sağda yerini alsın.
        Controls.Add(_breadcrumb);
        Controls.Add(_alarmSummaryButton);
    }

    public event EventHandler? OverviewRequested;

    public event EventHandler? AlarmSummaryRequested;

    /// <param name="canViewLine">
    /// Kullanıcı hat ekranlarını görebiliyor mu? Göremiyorsa (operatör) genel bakış bağlantısı ve
    /// alarm özeti düğmesi gösterilmez.
    /// </param>
    public void ShowLocation(ScreenKind screen, string? machineCode, bool canViewLine)
    {
        _breadcrumb.SuspendLayout();

        foreach (Control oldControl in _breadcrumb.Controls.Cast<Control>().ToArray())
        {
            _breadcrumb.Controls.Remove(oldControl);
            oldControl.Dispose();
        }

        bool isOverview = screen == ScreenKind.Overview;
        _breadcrumb.Controls.Add(CreateSegment(
            UiText.OverviewBreadcrumb,
            isCurrent: isOverview,
            onClick: isOverview || !canViewLine ? null : new Action(RequestOverview)));

        if (screen == ScreenKind.MachineDetail && machineCode is not null)
        {
            _breadcrumb.Controls.Add(CreateSeparator());
            _breadcrumb.Controls.Add(CreateSegment(machineCode, isCurrent: true, onClick: null));
        }
        else if (screen == ScreenKind.OperatorStation && machineCode is not null)
        {
            _breadcrumb.Controls.Add(CreateSeparator());
            _breadcrumb.Controls.Add(CreateSegment(UiText.OperatorStationBreadcrumb(machineCode), isCurrent: true, onClick: null));
        }
        else if (screen == ScreenKind.UserAdministration)
        {
            _breadcrumb.Controls.Add(CreateSeparator());
            _breadcrumb.Controls.Add(CreateSegment(UiText.UserAdministrationTitle, isCurrent: true, onClick: null));
        }
        else if (screen == ScreenKind.AlarmSummary)
        {
            _breadcrumb.Controls.Add(CreateSeparator());
            _breadcrumb.Controls.Add(CreateSegment(UiText.AlarmSummaryTitle, isCurrent: true, onClick: null));
        }

        _breadcrumb.ResumeLayout();
        _alarmSummaryButton.Enabled = screen != ScreenKind.AlarmSummary;
        _alarmSummaryButton.Visible = canViewLine;
    }

    public void ShowActiveAlarmCount(int activeAlarmCount) =>
        _alarmSummaryButton.Text = UiText.AlarmSummaryButton(activeAlarmCount);

    private void RequestOverview() => OverviewRequested?.Invoke(this, EventArgs.Empty);

    private static Control CreateSegment(string text, bool isCurrent, Action? onClick)
    {
        if (onClick is null)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = isCurrent ? HmiTheme.CardTitleFont : HmiTheme.BannerFont,
                ForeColor = HmiTheme.TextPrimary,
                Padding = new Padding(0, SegmentTopPadding, 0, 0),
            };
        }

        var link = new LinkLabel
        {
            Text = text,
            AutoSize = true,
            Font = HmiTheme.BannerFont,
            LinkColor = HmiTheme.TextSecondary,
            ActiveLinkColor = HmiTheme.TextPrimary,
            LinkBehavior = LinkBehavior.HoverUnderline,
            Padding = new Padding(0, SegmentTopPadding, 0, 0),
        };
        link.LinkClicked += (_, _) => onClick();
        return link;
    }

    private static Label CreateSeparator() =>
        new()
        {
            Text = UiText.BreadcrumbSeparator,
            AutoSize = true,
            Font = HmiTheme.BannerFont,
            ForeColor = HmiTheme.TextMuted,
            Padding = new Padding(0, SegmentTopPadding, 0, 0),
        };
}
