using InjectionHmi.Core.Alarms;

namespace InjectionHmi.WinForms.Theme;

/// <summary>
/// Alarm listelerinde kullanılan öncelik simgeleri (her öncelik için onaylı ve onaysız).
/// </summary>
internal static class AlarmIndicatorImages
{
    // Görüntü yüksekliği liste satır yüksekliğini de belirler: simge ortalanır, satır ferah olur.
    private const int ImageSize = 26;
    private const int IndicatorSize = 18;

    public static ImageList Create()
    {
        var imageList = new ImageList
        {
            ColorDepth = ColorDepth.Depth32Bit,
            ImageSize = new Size(ImageSize, ImageSize),
        };

        foreach (AlarmPriority priority in Enum.GetValues<AlarmPriority>())
        {
            foreach (bool isUnacknowledged in new[] { true, false })
            {
                imageList.Images.Add(GetKey(priority, isUnacknowledged), CreateImage(priority, isUnacknowledged));
            }
        }

        return imageList;
    }

    public static string GetKey(AlarmPriority priority, bool isUnacknowledged) =>
        $"{priority}-{(isUnacknowledged ? "Unacknowledged" : "Acknowledged")}";

    private static Bitmap CreateImage(AlarmPriority priority, bool isUnacknowledged)
    {
        var bitmap = new Bitmap(ImageSize, ImageSize);

        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        int offset = (ImageSize - IndicatorSize) / 2;
        AlarmIndicatorRenderer.Draw(graphics, new Rectangle(offset, offset, IndicatorSize, IndicatorSize), priority, isUnacknowledged);

        return bitmap;
    }
}
