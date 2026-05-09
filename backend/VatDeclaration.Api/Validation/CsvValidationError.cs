namespace VatDeclaration.Api.Validation;

public sealed class CsvValidationError
{
    public int Row { get; init; }
    public string Field { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}
