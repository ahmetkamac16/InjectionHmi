using InjectionHmi.Core.Alarms;

namespace InjectionHmi.WinForms.Theme;

/// <summary>
/// ISA-101 paleti, yazı tipleri ve ölçüler. Normal durum gri tonlarındadır; renk yalnızca anormal
/// durum ve alarm için kullanılır. Formlarda ve kontrollerde sabit renk kodu ya da ölçü yazılmaz.
/// </summary>
internal static class HmiTheme
{
    // Zemin koyu gri, kartlar açık gri: içerik kartlarla gruplanır, renk gerekmez.
    public static readonly Color Background = Color.FromArgb(218, 220, 222);
    public static readonly Color Surface = Color.FromArgb(244, 245, 246);
    public static readonly Color SurfaceAlternate = Color.FromArgb(234, 236, 238);
    public static readonly Color Border = Color.FromArgb(196, 199, 202);
    public static readonly Color CardShadow = Color.FromArgb(36, 0, 0, 0);

    public static readonly Color TextPrimary = Color.FromArgb(32, 34, 36);
    public static readonly Color TextSecondary = Color.FromArgb(88, 92, 96);
    public static readonly Color TextMuted = Color.FromArgb(150, 154, 158);

    public static readonly Color GaugeTrack = Color.FromArgb(214, 217, 220);
    public static readonly Color GaugeNormalBand = Color.FromArgb(176, 180, 184);
    public static readonly Color GaugeTarget = Color.FromArgb(64, 68, 72);
    public static readonly Color GaugePointer = Color.FromArgb(28, 30, 32);
    public static readonly Color TrendGrid = Color.FromArgb(226, 228, 230);

    /// <summary>Sınır dışı ama alarm olmayan değer (alarm renkleriyle karışmasın diye mor).</summary>
    public static readonly Color Abnormal = Color.FromArgb(128, 48, 160);

    public static readonly Color AlarmHigh = Color.FromArgb(220, 30, 30);
    public static readonly Color AlarmMedium = Color.FromArgb(245, 145, 0);
    public static readonly Color AlarmLow = Color.FromArgb(240, 210, 0);
    public static readonly Color AlarmSymbolText = Color.FromArgb(20, 20, 20);

    // Düğmeler: basılı ve seçili hâl renk değil gri tonuyla ayrılır; renk alarmlara ayrılmıştır.
    public static readonly Color ButtonSurface = Color.FromArgb(250, 250, 251);
    public static readonly Color ButtonHover = Color.FromArgb(236, 238, 240);
    public static readonly Color ButtonPressed = Color.FromArgb(214, 217, 220);
    public static readonly Color SelectedSurface = Color.FromArgb(70, 74, 78);
    public static readonly Color SelectedText = Color.FromArgb(245, 245, 245);

    public static readonly Font SmallFont = new("Segoe UI", 8F);
    public static readonly Font CaptionFont = new("Segoe UI", 9F);
    public static readonly Font CaptionBoldFont = new("Segoe UI Semibold", 9F);
    public static readonly Font ValueFont = new("Segoe UI Semibold", 11F);
    public static readonly Font TitleFont = new("Segoe UI Semibold", 12F);
    public static readonly Font CardTitleFont = new("Segoe UI Semibold", 10F);
    public static readonly Font BannerFont = new("Segoe UI", 10F);
    public static readonly Font BannerBoldFont = new("Segoe UI Semibold", 10F);
    public static readonly Font HeaderTitleFont = new("Segoe UI Semibold", 15F);

    // Operatör istasyonu: dokunmatik ekranda uzaktan okunacak büyük yazılar.
    public static readonly Font StationTextFont = new("Segoe UI", 11F);
    public static readonly Font StationButtonFont = new("Segoe UI Semibold", 12F);
    public static readonly Font StationTitleFont = new("Segoe UI Semibold", 16F);
    public static readonly Font StationValueFont = new("Segoe UI Semibold", 24F);

    // Ölçüler: boşluklar ve köşe yarıçapı tek yerden yönetilir.
    public const int SpacingSmall = 6;
    public const int Spacing = 10;
    public const int SpacingLarge = 16;
    public const int CornerRadius = 8;
    public const int ShadowOffset = 2;
    public const int CardTitleHeight = 30;

    public static Color ForPriority(AlarmPriority priority) => priority switch
    {
        AlarmPriority.High => AlarmHigh,
        AlarmPriority.Medium => AlarmMedium,
        _ => AlarmLow,
    };
}
