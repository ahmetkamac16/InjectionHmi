using System.ComponentModel;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Presenters;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Screens;

/// <summary>
/// Alarm özeti: hattın tüm alarmları, operatörün ilgilenmesi gereken sırayla. Alarmlar buradan onaylanır.
/// </summary>
internal sealed class AlarmSummaryScreen : UserControl, IHmiScreen
{
    private const int ContentPadding = HmiTheme.Spacing;

    private readonly AlarmListPanel _alarmListPanel;
    private readonly CardPanel _card = new() { Dock = DockStyle.Fill, Title = UiText.AlarmSummaryTitle };

    public AlarmSummaryScreen(AlarmAcknowledgementPresenter alarmPresenter)
    {
        ArgumentNullException.ThrowIfNull(alarmPresenter);

        BackColor = HmiTheme.Background;
        Padding = new Padding(ContentPadding);

        _alarmListPanel = new AlarmListPanel(alarmPresenter) { Dock = DockStyle.Fill };

        _card.Controls.Add(_alarmListPanel);
        Controls.Add(_card);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control View => this;

    public void ShowSnapshot(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _alarmListPanel.ShowAlarms(snapshot.Alarms, snapshot);

        string detail = UiText.ActiveAlarmCount(snapshot.ActiveAlarmCount);

        if (_card.TitleDetail != detail)
        {
            _card.TitleDetail = detail;
            _card.Invalidate();
        }
    }
}
