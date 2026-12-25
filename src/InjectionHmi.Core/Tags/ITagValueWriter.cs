namespace InjectionHmi.Core.Tags;

/// <summary>
/// Tag değerlerini oluştukları anda kalıcı hale getirir: anlık değer güncellenir,
/// değer deadband'i aştıysa geçmişe de yazılır. Hepsi tek transaction içindedir.
/// </summary>
public interface ITagValueWriter
{
    Task WriteAsync(IReadOnlyCollection<TagSample> samples, CancellationToken cancellationToken);
}
