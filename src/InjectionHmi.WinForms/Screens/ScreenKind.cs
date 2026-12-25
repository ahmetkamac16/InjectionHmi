namespace InjectionHmi.WinForms.Screens;

/// <summary>
/// Ekran hiyerarşisi: Seviye 1 hat genel bakış, Seviye 3 makine detayı; alarm özeti her yerden açılır.
/// </summary>
internal enum ScreenKind
{
    Overview = 1,
    MachineDetail = 3,
    AlarmSummary = 10,
}
