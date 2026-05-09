using FluentAssertions;
using VatDeclaration.Api.Validation;

namespace VatDeclaration.Api.Tests;

public sealed class CsvRowValidatorTests
{
    private readonly CsvRowValidator _sut = new();

    // Helper: run validator and return errors + valid row
    private (IReadOnlyList<CsvValidationError> errors, VatDeclaration.Api.Models.InvoiceRow? row) Validate(
        string invoiceNumber,
        string netAmount,
        string vatRate,
        HashSet<string>? seen = null)
    {
        seen ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var errors = _sut.Validate(2, invoiceNumber, netAmount, vatRate, seen, out var row);
        return (errors, row);
    }

    // ─── Happy path ──────────────────────────────────────────────────────────

    [Theory]
    [InlineData("INV-001", "1000", "27")]
    [InlineData("INV-002", "999.99", "5")]
    [InlineData("INV-003", "0.01", "18")]
    [InlineData("INV-004", "100", "0")]
    public void Valid_row_returns_no_errors_and_populated_row(
        string invoiceNumber, string netAmount, string vatRate)
    {
        var (errors, row) = Validate(invoiceNumber, netAmount, vatRate);

        errors.Should().BeEmpty();
        row.Should().NotBeNull();
        row!.InvoiceNumber.Should().Be(invoiceNumber.Trim());
        row.NetAmount.Should().Be(decimal.Parse(netAmount,
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture));
        row.VatRate.Should().Be(int.Parse(vatRate));
    }

    [Fact]
    public void Valid_row_is_added_to_seenInvoiceNumbers()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Validate("INV-001", "100", "27", seen);
        seen.Should().Contain("INV-001");
    }

    // ─── InvoiceNumber ───────────────────────────────────────────────────────

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_invoiceNumber_returns_error(string invoiceNumber)
    {
        var (errors, row) = Validate(invoiceNumber, "100", "27");

        errors.Should().ContainSingle(e =>
            e.Field == "InvoiceNumber" &&
            e.Message.Contains("required"));
        row.Should().BeNull();
    }

    [Fact]
    public void Duplicate_invoiceNumber_returns_error()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "INV-001" };
        var (errors, row) = Validate("INV-001", "100", "27", seen);

        errors.Should().ContainSingle(e =>
            e.Field == "InvoiceNumber" &&
            e.Message.Contains("Duplicate"));
        row.Should().BeNull();
    }

    [Fact]
    public void Duplicate_check_is_case_insensitive()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "inv-001" };
        var (errors, _) = Validate("INV-001", "100", "27", seen);
        errors.Should().ContainSingle(e => e.Field == "InvoiceNumber");
    }

    // ─── NetAmount ───────────────────────────────────────────────────────────

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    public void Non_numeric_netAmount_returns_error(string netAmount)
    {
        var (errors, row) = Validate("INV-001", netAmount, "27");

        errors.Should().ContainSingle(e =>
            e.Field == "NetAmount" &&
            e.Message.Contains("not a valid decimal"));
        row.Should().BeNull();
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("-0.01")]
    public void Zero_or_negative_netAmount_returns_error(string netAmount)
    {
        var (errors, row) = Validate("INV-001", netAmount, "27");

        errors.Should().ContainSingle(e =>
            e.Field == "NetAmount" &&
            e.Message.Contains("greater than zero"));
        row.Should().BeNull();
    }

    // ─── VATRate ─────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("27.5")]
    public void Non_integer_vatRate_returns_error(string vatRate)
    {
        var (errors, row) = Validate("INV-001", "100", vatRate);

        errors.Should().ContainSingle(e =>
            e.Field == "VATRate" &&
            e.Message.Contains("not a valid integer"));
        row.Should().BeNull();
    }

    [Theory]
    [InlineData("1")]
    [InlineData("10")]
    [InlineData("25")]
    [InlineData("100")]
    public void Unsupported_vatRate_returns_error(string vatRate)
    {
        var (errors, row) = Validate("INV-001", "100", vatRate);

        errors.Should().ContainSingle(e =>
            e.Field == "VATRate" &&
            e.Message.Contains("not a valid Hungarian VAT rate"));
        row.Should().BeNull();
    }

    // ─── Row number propagation ───────────────────────────────────────────────

    [Fact]
    public void Error_carries_supplied_csvLineNumber()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var errors = _sut.Validate(5, "", "100", "27", seen, out _);
        errors.Should().ContainSingle(e => e.Row == 5);
    }

    // ─── Multiple errors on one row ───────────────────────────────────────────

    [Fact]
    public void Row_with_multiple_invalid_fields_reports_all_errors()
    {
        var (errors, row) = Validate("", "abc", "99");

        errors.Should().HaveCount(3);
        errors.Select(e => e.Field).Should().BeEquivalentTo(
            ["InvoiceNumber", "NetAmount", "VATRate"]);
        row.Should().BeNull();
    }

    // ─── Whitespace trimming ──────────────────────────────────────────────────

    [Fact]
    public void InvoiceNumber_with_leading_trailing_spaces_is_trimmed()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var (errors, row) = Validate("  INV-001  ", "100", "27", seen);

        errors.Should().BeEmpty();
        row!.InvoiceNumber.Should().Be("INV-001");
        seen.Should().Contain("INV-001");
    }
}
