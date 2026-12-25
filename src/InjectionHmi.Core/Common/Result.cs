namespace InjectionHmi.Core.Common;

/// <summary>
/// Bir işlemin başarılı olup olmadığını taşır. İş kuralı ihlalleri exception yerine
/// bu tiple döndürülür; exception yalnızca beklenmeyen durumlar içindir.
/// </summary>
public sealed class Result
{
    private Result(bool isSuccess, Error error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public Error Error { get; }

    public static Result Success() => new(true, Error.None);

    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        if (error == Error.None)
        {
            throw new ArgumentException("A failure result requires an error.", nameof(error));
        }

        return new Result(false, error);
    }
}
