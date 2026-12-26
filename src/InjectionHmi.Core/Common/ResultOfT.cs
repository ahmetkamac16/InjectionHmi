namespace InjectionHmi.Core.Common;

/// <summary>
/// Değer döndüren işlemin sonucu: başarılıysa değer, değilse iş kuralı hatası.
/// </summary>
public sealed class Result<TValue>
{
    private readonly TValue? _value;

    private Result(TValue? value, bool isSuccess, Error error)
    {
        _value = value;
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public Error Error { get; }

    /// <summary>Başarılı sonucun değeri; başarısız sonuçta okunursa exception fırlatır.</summary>
    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

    public static Result<TValue> Success(TValue value) => new(value, true, Error.None);

    public static Result<TValue> Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        if (error == Error.None)
        {
            throw new ArgumentException("A failure result requires an error.", nameof(error));
        }

        return new Result<TValue>(default, false, error);
    }
}
