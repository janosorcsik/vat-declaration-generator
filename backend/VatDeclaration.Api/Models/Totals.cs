namespace VatDeclaration.Api.Models;

public sealed class Totals
{
    public decimal TotalNet { get; init; }
    public decimal TotalVat { get; init; }
    public decimal TotalGross { get; init; }
}
