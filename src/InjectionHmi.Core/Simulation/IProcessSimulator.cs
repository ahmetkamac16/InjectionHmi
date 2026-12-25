namespace InjectionHmi.Core.Simulation;

/// <summary>
/// Sentetik proses verisi üreten döngü. İptal edilene kadar çalışır.
/// </summary>
public interface IProcessSimulator
{
    Task RunAsync(CancellationToken cancellationToken);
}
