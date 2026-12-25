using InjectionHmi.WinForms.Localization;

namespace InjectionHmi.WinForms.Shell;

/// <summary>
/// Uygulamanın ana penceresi (shell). İleride üst bant, gezinme ve ekran alanını barındıracak.
/// </summary>
internal partial class MainForm : Form
{
    public MainForm()
    {
        InitializeComponent();
        Text = UiText.MainWindowTitle;
    }
}
