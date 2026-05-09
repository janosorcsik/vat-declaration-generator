using FluentAssertions;
using VatDeclaration.Api.Models;
using VatDeclaration.Api.Services;

namespace VatDeclaration.Api.Tests;

public sealed class VatCalculatorServiceTests
{
    private static readonly VatCalculatorService Sut = new();

    private static InvoiceRow Row(string inv, decimal net, int rate) =>
        new() { InvoiceNumber = inv, NetAmount = net, VatRate = rate };

    // ─── Grouping ─────────────────────────────────────────────────────────────

    [Fact]
    public void Single_group_is_created_for_one_vat_rate()
    {
        var rows = new List<InvoiceRow>
        {
            Row("INV-001", 100m, 27),
            Row("INV-002", 200m, 27)
        };

        var report = Sut.Calculate(rows);

        report.Groups.Should().HaveCount(1);
        report.Groups[0].VatRate.Should().Be(27);
    }

    [Fact]
    public void Groups_are_ordered_ascending_by_vat_rate()
    {
        var rows = new List<InvoiceRow>
        {
            Row("INV-001", 100m, 27),
            Row("INV-002", 100m, 0),
            Row("INV-003", 100m, 5),
            Row("INV-004", 100m, 18)
        };

        var report = Sut.Calculate(rows);

        report.Groups.Select(g => g.VatRate)
            .Should().Equal([0, 5, 18, 27]);
    }

    [Fact]
    public void Each_group_contains_only_rows_for_its_rate()
    {
        var rows = new List<InvoiceRow>
        {
            Row("INV-001", 100m, 27),
            Row("INV-002", 200m, 5),
            Row("INV-003", 300m, 27)
        };

        var report = Sut.Calculate(rows);
        var group27 = report.Groups.Single(g => g.VatRate == 27);

        group27.TotalNet.Should().Be(400m);
    }

    // ─── Totals ───────────────────────────────────────────────────────────────

    [Fact]
    public void TotalNet_is_sum_of_all_net_amounts()
    {
        var rows = new List<InvoiceRow>
        {
            Row("INV-001", 100m, 27),
            Row("INV-002", 200m, 5)
        };

        var report = Sut.Calculate(rows);
        report.Totals.TotalNet.Should().Be(300m);
    }

    [Fact]
    public void TotalGross_equals_TotalNet_plus_TotalVat_for_each_group()
    {
        var rows = new List<InvoiceRow> { Row("INV-001", 1000m, 27) };

        var report = Sut.Calculate(rows);
        var group = report.Groups[0];

        group.TotalGross.Should().Be(group.TotalNet + group.TotalVat);
    }

    [Fact]
    public void Document_level_TotalGross_equals_sum_of_group_grosses()
    {
        var rows = new List<InvoiceRow>
        {
            Row("INV-001", 100m, 27),
            Row("INV-002", 200m, 5)
        };

        var report = Sut.Calculate(rows);
        report.Totals.TotalGross.Should()
            .Be(report.Groups.Sum(g => g.TotalGross));
    }

    // ─── VAT calculation ──────────────────────────────────────────────────────

    [Fact]
    public void Vat27_calculated_correctly()
    {
        var rows = new List<InvoiceRow> { Row("INV-001", 1000m, 27) };

        var report = Sut.Calculate(rows);
        report.Groups[0].TotalVat.Should().Be(270m);
    }

    [Fact]
    public void Vat0_produces_zero_vat()
    {
        var rows = new List<InvoiceRow> { Row("INV-001", 1000m, 0) };

        var report = Sut.Calculate(rows);
        report.Groups[0].TotalVat.Should().Be(0m);
    }

    [Fact]
    public void Empty_rows_returns_empty_groups_and_zero_totals()
    {
        var report = Sut.Calculate([]);

        report.Groups.Should().BeEmpty();
        report.Totals.TotalNet.Should().Be(0m);
        report.Totals.TotalVat.Should().Be(0m);
        report.Totals.TotalGross.Should().Be(0m);
    }

    // ─── Rounding: AwayFromZero (not banker's rounding) ───────────────────────

    [Fact]
    public void Midpoint_vat_rounds_away_from_zero_not_to_even()
    {
        // 1.00 * 27 / 100 = 0.27 — not a midpoint; use a case where ToEven differs.
        // 0.185 * 100 = 18.5 → AwayFromZero = 0.19, ToEven = 0.18
        // NetAmount = 1m, VatRate = 5 → 1 * 5 / 100 = 0.05 — no midpoint here.
        // Craft a precise midpoint: NetAmount = 0.1m, VatRate = 5 → 0.005
        //   AwayFromZero → 0.01, ToEven (banker's) → 0.00
        var rows = new List<InvoiceRow>
        {
            new() { InvoiceNumber = "INV-001", NetAmount = 0.1m, VatRate = 5 }
        };

        var report = Sut.Calculate(rows);
        // With AwayFromZero: Math.Round(0.005, 2, AwayFromZero) = 0.01
        report.Groups[0].TotalVat.Should().Be(0.01m);
    }

    [Fact]
    public void Rounding_is_per_row_then_summed()
    {
        // Two rows each yielding a midpoint so that per-row rounding matters
        // 0.1 * 5 / 100 = 0.005 → rounds to 0.01 × 2 rows = 0.02 total VAT
        var rows = new List<InvoiceRow>
        {
            new() { InvoiceNumber = "INV-001", NetAmount = 0.1m, VatRate = 5 },
            new() { InvoiceNumber = "INV-002", NetAmount = 0.1m, VatRate = 5 }
        };

        var report = Sut.Calculate(rows);
        report.Groups[0].TotalVat.Should().Be(0.02m);
    }
}
