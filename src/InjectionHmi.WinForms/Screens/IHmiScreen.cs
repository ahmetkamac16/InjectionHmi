using InjectionHmi.Core.Synchronization;

namespace InjectionHmi.WinForms.Screens;

/// <summary>
/// Ana pencerenin içerik alanında gösterilen bir ekran.
/// </summary>
internal interface IHmiScreen
{
    Control View { get; }

    /// <summary>UI thread'inde, her yeni anlık görüntüde çağrılır.</summary>
    void ShowSnapshot(HmiSnapshot snapshot);
}
