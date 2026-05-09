using VatDeclaration.Api.Models;

namespace VatDeclaration.Api.Services;

public interface IVatCalculatorService
{
    VatReportResponse Calculate(IReadOnlyList<InvoiceRow> rows);
}

public sealed class VatCalculatorService : IVatCalculatorService
{
    public VatReportResponse Calculate(IReadOnlyList<InvoiceRow> rows)
    {
        var groups = rows
            .GroupBy(r => r.VatRate)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var totalNet = g.Sum(r => r.NetAmount);
                var totalVat = g.Sum(r => Math.Round(r.NetAmount * r.VatRate / 100m, 2));
                return new VatGroup
                {
                    VatRate = g.Key,
                    TotalNet = totalNet,
                    TotalVat = totalVat,
                    TotalGross = totalNet + totalVat
                };
            })
            .ToList();

        var totals = new Totals
        {
            TotalNet = groups.Sum(g => g.TotalNet),
            TotalVat = groups.Sum(g => g.TotalVat),
            TotalGross = groups.Sum(g => g.TotalGross)
        };

        return new VatReportResponse { Groups = groups, Totals = totals };
    }
}
