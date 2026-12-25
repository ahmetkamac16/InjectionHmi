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
    private const int ContentPadding = 12;
    private const int TitleHeight = 36;

    private readonly AlarmListPanel _alarmListPanel;

    public AlarmSummaryScreen(AlarmAcknowledgementPresenter alarmPresenter)
    {
        ArgumentNullException.ThrowIfNull(alarmPresenter);

        BackColor = HmiTheme.Background;
        Padding = new Padding(ContentPadding);

        _alarmListPanel = new AlarmListPanel(alarmPresenter) { Dock = DockStyle.Fill };

        var title = new Label
        {
            Text = UiText.AlarmSummaryTitle,
            Dock = DockStyle.Top,
            Height = TitleHeight,
            Font = HmiTheme.TitleFont,
            ForeColor = HmiTheme.TextPrimary,
            TextAlign = ContentAlignment.MiddleLeft,
        };

        Controls.Add(_alarmListPanel);
        Controls.Add(title);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control View => this;

    public void ShowSnapshot(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _alarmListPanel.ShowAlarms(snapshot.Alarms, snapshot);
    }
}
