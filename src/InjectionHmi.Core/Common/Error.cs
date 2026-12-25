namespace InjectionHmi.Core.Common;

/// <summary>
/// Bir iş kuralı ihlalini tanımlar. Code makine tarafından okunur (arayüz bu koda göre
/// Türkçe metni seçer), Description ise loglar ve geliştiriciler içindir.
/// </summary>
public sealed record Error(string Code, string Description)
{
    public static readonly Error None = new(string.Empty, string.Empty);
}
