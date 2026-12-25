namespace InjectionHmi.Core.Common;

/// <summary>
/// Sistem zamanına erişim soyutlaması. Kodda DateTime.Now yerine kullanılır;
/// simülasyon hızlandırma ve birim testleri bu arayüze dayanır.
/// </summary>
public interface IClock
{
    /// <summary>Şu anki zaman (UTC).</summary>
    DateTime UtcNow { get; }
}
