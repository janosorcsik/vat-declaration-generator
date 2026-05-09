using VatDeclaration.Api.Validation;

namespace VatDeclaration.Api.Core;

/// <summary>
/// Discriminated-union style result. Either <see cref="IsSuccess"/> is true
/// and <see cref="Value"/> is populated, or <see cref="IsSuccess"/> is false
/// and <see cref="Errors"/> is non-empty.
/// </summary>
public sealed class Result<T>
{
    public T? Value { get; }
    public IReadOnlyList<CsvValidationError> Errors { get; }
    public bool IsSuccess { get; }

    private Result(T value)
    {
        Value = value;
        Errors = [];
        IsSuccess = true;
    }

    private Result(IReadOnlyList<CsvValidationError> errors)
    {
        Value = default;
        Errors = errors;
        IsSuccess = false;
    }

    public static Result<T> Success(T value) => new(value);

    public static Result<T> Failure(IReadOnlyList<CsvValidationError> errors) => new(errors);
}
