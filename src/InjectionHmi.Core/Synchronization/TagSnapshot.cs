using InjectionHmi.Core.Tags;

namespace InjectionHmi.Core.Synchronization;

/// <summary>
/// Bir tag'in tanımı ve anlık değeri. Value, tag için henüz değer yazılmadıysa null'dır.
/// </summary>
public sealed record TagSnapshot(
    int Id,
    int? MachineId,
    string Name,
    string Unit,
    string Description,
    TagDataType DataType,
    LimitRange? Limits,
    TagValue? Value);
