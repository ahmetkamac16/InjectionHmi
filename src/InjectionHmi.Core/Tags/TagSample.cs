namespace InjectionHmi.Core.Tags;

/// <summary>
/// Belirli bir tag için okunmuş tek bir değer.
/// </summary>
public readonly record struct TagSample(int TagId, TagValue Value);
