namespace InjectionHmi.WinForms.Screens;

/// <summary>
/// Ekran hiyerarşisi: Seviye 1 hat genel bakış, Seviye 3 makine detayı; alarm özeti her yerden açılır.
/// Operatör istasyonu makinenin başındaki terminal ekranıdır (vardiya amiri ekranlarından ayrı).
/// Giriş ve ilk kurulum oturum açılmadan görülen tek ekranlardır.
/// </summary>
internal enum ScreenKind
{
    Overview = 1,
    MachineDetail = 3,
    AlarmSummary = 10,
    OperatorStation = 20,
    Login = 30,
    InitialSetup = 31,
    UserAdministration = 40,
}
