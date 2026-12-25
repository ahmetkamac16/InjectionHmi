using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Synchronization;

/// <summary>
/// Uygulama açılırken veritabanının kullanıma hazır olup olmadığını kontrol eder.
/// </summary>
public interface IDatabaseStartupCheck
{
    Task<Result> CheckAsync(CancellationToken cancellationToken);
}
