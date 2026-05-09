using System.Text;
using FluentAssertions;
using VatDeclaration.Api.Services;
using VatDeclaration.Api.Validation;

namespace VatDeclaration.Api.Tests;

public sealed class CsvParserServiceTests
{
    // Build a real CsvParserService wired with a real CsvRowValidator (integration-style unit test)
    private static CsvParserService CreateSut() => new(new CsvRowValidator());

    private static Stream ToStream(string csv)
        => new MemoryStream(Encoding.UTF8.GetBytes(csv));

    // ─── Empty file ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Empty_file_returns_failure_with_file_error()
    {
        var sut = CreateSut();
        var result = await sut.ParseAsync(ToStream(string.Empty));

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e =>
            e.Row == 0 &&
            e.Field == "File" &&
            e.Message.Contains("empty"));
    }

    [Fact]
    public async Task Header_only_file_no_data_rows_returns_success_empty_list()
    {
        var sut = CreateSut();
        var csv = "InvoiceNumber,NetAmount,VATRate\n";
        var result = await sut.ParseAsync(ToStream(csv));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    // ─── Wrong headers ────────────────────────────────────────────────────────

    [Fact]
    public async Task Wrong_headers_returns_failure_with_file_error()
    {
        var sut = CreateSut();
        var csv = "Invoice,Amount,Rate\nINV-001,100,27\n";
        var result = await sut.ParseAsync(ToStream(csv));

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e =>
            e.Row == 0 &&
            e.Field == "File" &&
            e.Message.Contains("missing required headers"));
    }

    [Fact]
    public async Task Missing_one_required_header_returns_failure()
    {
        var sut = CreateSut();
        var csv = "InvoiceNumber,NetAmount\nINV-001,100\n";  // VATRate missing
        var result = await sut.ParseAsync(ToStream(csv));

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Field == "File");
    }

    // ─── Valid CSV ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Valid_csv_returns_success_with_all_rows()
    {
        var sut = CreateSut();
        var csv = """
            InvoiceNumber,NetAmount,VATRate
            INV-001,100,27
            INV-002,200,5
            INV-003,300,0
            """;
        var result = await sut.ParseAsync(ToStream(csv));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(3);

        result.Value![0].InvoiceNumber.Should().Be("INV-001");
        result.Value![0].NetAmount.Should().Be(100m);
        result.Value![0].VatRate.Should().Be(27);

        result.Value![1].InvoiceNumber.Should().Be("INV-002");
        result.Value![2].InvoiceNumber.Should().Be("INV-003");
    }

    [Fact]
    public async Task Csv_with_extra_whitespace_is_trimmed()
    {
        var sut = CreateSut();
        var csv = """
            InvoiceNumber , NetAmount , VATRate
             INV-001 , 100 , 27
            """;
        var result = await sut.ParseAsync(ToStream(csv));

        result.IsSuccess.Should().BeTrue();
        result.Value![0].InvoiceNumber.Should().Be("INV-001");
    }

    // ─── Row-level validation errors ─────────────────────────────────────────

    [Fact]
    public async Task Duplicate_invoice_numbers_returns_failure()
    {
        var sut = CreateSut();
        var csv = """
            InvoiceNumber,NetAmount,VATRate
            INV-001,100,27
            INV-001,200,5
            """;
        var result = await sut.ParseAsync(ToStream(csv));

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e =>
            e.Field == "InvoiceNumber" &&
            e.Message.Contains("Duplicate"));
    }

    [Fact]
    public async Task Mixed_valid_and_invalid_rows_returns_failure_with_all_errors()
    {
        var sut = CreateSut();
        var csv = """
            InvoiceNumber,NetAmount,VATRate
            INV-001,100,27
            ,abc,99
            INV-003,-50,5
            """;
        var result = await sut.ParseAsync(ToStream(csv));

        result.IsSuccess.Should().BeFalse();
        // Row 3 (line 3): empty invoice + bad netAmount + invalid vatRate = 3 errors
        // Row 4 (line 4): negative netAmount = 1 error
        result.Errors.Should().HaveCount(4);
    }

    [Fact]
    public async Task Error_row_numbers_match_csv_line_numbers()
    {
        var sut = CreateSut();
        var csv = """
            InvoiceNumber,NetAmount,VATRate
            INV-001,100,27
            ,200,5
            """;
        var result = await sut.ParseAsync(ToStream(csv));

        // Header = line 1, first data row = line 2, second data row = line 3
        result.Errors.Should().ContainSingle(e => e.Row == 3);
    }

    [Fact]
    public async Task All_invalid_rows_returns_failure_no_rows_in_value()
    {
        var sut = CreateSut();
        var csv = """
            InvoiceNumber,NetAmount,VATRate
            ,abc,99
            """;
        var result = await sut.ParseAsync(ToStream(csv));

        result.IsSuccess.Should().BeFalse();
        result.Value.Should().BeNull();
    }

    // ─── Header case sensitivity ──────────────────────────────────────────────

    [Fact]
    public async Task Headers_matched_case_insensitively_in_AreHeadersValid_but_field_access_requires_exact_case()
    {
        // AreHeadersValid uses OrdinalIgnoreCase, so lowercase headers PASS the
        // header check. However CsvHelper's GetField("InvoiceNumber") matches
        // by exact name — so rows with lowercase headers will produce validation
        // errors (empty fields). This test documents the actual observed behaviour.
        var sut = CreateSut();
        var csv = """
            invoicenumber,netamount,vatrate
            INV-001,100,27
            """;
        var result = await sut.ParseAsync(ToStream(csv));

        // Headers pass validation, but GetField returns null for each column
        // → row-level errors are raised
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().NotBeEmpty();
    }
}
