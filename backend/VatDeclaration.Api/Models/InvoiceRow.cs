namespace VatDeclaration.Api.Models;

public sealed class InvoiceRow
{
    public string InvoiceNumber { get; init; } = string.Empty;
    public decimal NetAmount { get; init; }
    public int VatRate { get; init; }
}
