using InjectionHmi.Core.Alarms;

namespace InjectionHmi.WinForms.Theme;

/// <summary>
/// ISA-101 paleti ve yazı tipleri. Normal durum gri tonlarındadır; renk yalnızca anormal
/// durum ve alarm için kullanılır. Formlarda ve kontrollerde sabit renk kodu yazılmaz.
/// </summary>
internal static class HmiTheme
{
    public static readonly Color Background = Color.FromArgb(214, 214, 214);
    public static readonly Color Surface = Color.FromArgb(230, 230, 230);
    public static readonly Color Border = Color.FromArgb(165, 165, 165);

    public static readonly Color TextPrimary = Color.FromArgb(30, 30, 30);
    public static readonly Color TextSecondary = Color.FromArgb(85, 85, 85);
    public static readonly Color TextMuted = Color.FromArgb(150, 150, 150);

    public static readonly Color GaugeTrack = Color.FromArgb(200, 200, 200);
    public static readonly Color GaugeNormalBand = Color.FromArgb(168, 168, 168);
    public static readonly Color GaugeTarget = Color.FromArgb(60, 60, 60);
    public static readonly Color GaugePointer = Color.FromArgb(25, 25, 25);

    /// <summary>Sınır dışı ama alarm olmayan değer (alarm renkleriyle karışmasın diye mor).</summary>
    public static readonly Color Abnormal = Color.FromArgb(128, 48, 160);

    public static readonly Color AlarmHigh = Color.FromArgb(220, 30, 30);
    public static readonly Color AlarmMedium = Color.FromArgb(245, 145, 0);
    public static readonly Color AlarmLow = Color.FromArgb(240, 210, 0);
    public static readonly Color AlarmSymbolText = Color.FromArgb(20, 20, 20);

    public static readonly Font SmallFont = new("Segoe UI", 8F);
    public static readonly Font CaptionFont = new("Segoe UI", 9F);
    public static readonly Font CaptionBoldFont = new("Segoe UI", 9F, FontStyle.Bold);
    public static readonly Font ValueFont = new("Segoe UI", 11F, FontStyle.Bold);
    public static readonly Font TitleFont = new("Segoe UI", 12F, FontStyle.Bold);
    public static readonly Font BannerFont = new("Segoe UI", 10F);
    public static readonly Font BannerBoldFont = new("Segoe UI", 10F, FontStyle.Bold);

    // Operatör istasyonu: dokunmatik ekranda uzaktan okunacak büyük yazılar.
    public static readonly Font StationTextFont = new("Segoe UI", 11F);
    public static readonly Font StationButtonFont = new("Segoe UI", 12F, FontStyle.Bold);
    public static readonly Font StationTitleFont = new("Segoe UI", 16F, FontStyle.Bold);
    public static readonly Font StationValueFont = new("Segoe UI", 24F, FontStyle.Bold);

    // Seçili düğme (ör. hurda nedeni): renk değil koyu gri zemin; renk alarmlara ayrılmıştır.
    public static readonly Color SelectedSurface = Color.FromArgb(70, 70, 70);
    public static readonly Color SelectedText = Color.FromArgb(245, 245, 245);

    public static Color ForPriority(AlarmPriority priority) => priority switch
    {
        AlarmPriority.High => AlarmHigh,
        AlarmPriority.Medium => AlarmMedium,
        _ => AlarmLow,
    };
}
