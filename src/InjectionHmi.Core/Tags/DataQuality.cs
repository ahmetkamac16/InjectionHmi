namespace InjectionHmi.Core.Tags;

/// <summary>
/// Bir değerin güvenilirliği (OPC UA StatusCode karşılığı).
/// </summary>
public enum DataQuality
{
    Good = 0,
    Uncertain = 1,
    Bad = 2,
}
