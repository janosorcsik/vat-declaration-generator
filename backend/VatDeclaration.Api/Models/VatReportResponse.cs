namespace VatDeclaration.Api.Models;

public sealed class VatReportResponse
{
    public IReadOnlyList<VatGroup> Groups { get; init; } = [];
    public Totals Totals { get; init; } = new();
}
