namespace VatDeclaration.Api.Models;

public sealed class VatGroup
{
    public int VatRate { get; init; }
    public decimal TotalNet { get; init; }
    public decimal TotalVat { get; init; }
    public decimal TotalGross { get; init; }
}
