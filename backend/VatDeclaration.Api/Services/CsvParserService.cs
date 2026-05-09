using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using VatDeclaration.Api.Models;
using VatDeclaration.Api.Validation;

namespace VatDeclaration.Api.Services;

public sealed class ParseResult
{
    public IReadOnlyList<InvoiceRow> Rows { get; init; } = [];
    public IReadOnlyList<CsvValidationError> Errors { get; init; } = [];
    public bool HasErrors => Errors.Count > 0;
}

public interface ICsvParserService
{
    /// <summary>
    /// Parses the CSV stream. Returns a ParseResult with rows on success,
    /// or a list of validation errors on business rule violations.
    /// Throws <see cref="InvalidCsvFormatException"/> for structural/format errors.
    /// </summary>
    Task<ParseResult> ParseAsync(Stream stream);
}

public sealed class InvalidCsvFormatException(string message) : Exception(message);

public sealed class CsvParserService : ICsvParserService
{
    public async Task<ParseResult> ParseAsync(Stream stream)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            TrimOptions = TrimOptions.Trim,
            MissingFieldFound = null,
            BadDataFound = context =>
                throw new InvalidCsvFormatException(
                    $"Invalid CSV data at row {context.Context?.Parser?.Row}: {context.RawRecord?.Trim()}")
        };

        using var reader = new StreamReader(stream, leaveOpen: true);
        using var csv = new CsvReader(reader, config);

        // Read header and validate required columns
        if (!await csv.ReadAsync())
        {
            throw new InvalidCsvFormatException("The CSV file is empty.");
        }

        csv.ReadHeader();

        var headers = csv.HeaderRecord ?? [];
        if (!CsvValidationRules.AreHeadersValid(headers))
        {
            throw new InvalidCsvFormatException(
                $"CSV is missing required headers. Expected: {string.Join(", ", CsvValidationRules.RequiredHeaders)}. " +
                $"Found: {string.Join(", ", headers)}");
        }

        var rows = new List<InvoiceRow>();
        var errors = new List<CsvValidationError>();
        var seenInvoiceNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var dataRowNumber = 1; // 1-based, excluding header

        while (await csv.ReadAsync())
        {
            dataRowNumber++;
            var rawInvoiceNumber = csv.GetField("InvoiceNumber") ?? string.Empty;
            var rawNetAmount = csv.GetField("NetAmount") ?? string.Empty;
            var rawVatRate = csv.GetField("VATRate") ?? string.Empty;

            var invoiceNumber = rawInvoiceNumber.Trim();
            var rowHasError = false;

            // Validate InvoiceNumber
            if (string.IsNullOrWhiteSpace(invoiceNumber))
            {
                errors.Add(new CsvValidationError
                {
                    Row = dataRowNumber,
                    Field = "InvoiceNumber",
                    Message = "InvoiceNumber is required and cannot be empty."
                });
                rowHasError = true;
            }
            else if (seenInvoiceNumbers.Contains(invoiceNumber))
            {
                errors.Add(new CsvValidationError
                {
                    Row = dataRowNumber,
                    Field = "InvoiceNumber",
                    Message = $"Duplicate invoice number '{invoiceNumber}'."
                });
                rowHasError = true;
            }

            // Validate NetAmount
            if (!decimal.TryParse(rawNetAmount, NumberStyles.Any, CultureInfo.InvariantCulture, out var netAmount))
            {
                errors.Add(new CsvValidationError
                {
                    Row = dataRowNumber,
                    Field = "NetAmount",
                    Message = $"NetAmount '{rawNetAmount}' is not a valid decimal number."
                });
                rowHasError = true;
            }
            else if (netAmount <= 0)
            {
                errors.Add(new CsvValidationError
                {
                    Row = dataRowNumber,
                    Field = "NetAmount",
                    Message = $"NetAmount must be greater than zero. Got: {netAmount}."
                });
                rowHasError = true;
            }

            // Validate VATRate
            if (!int.TryParse(rawVatRate, out var vatRate))
            {
                errors.Add(new CsvValidationError
                {
                    Row = dataRowNumber,
                    Field = "VATRate",
                    Message = $"VATRate '{rawVatRate}' is not a valid integer."
                });
                rowHasError = true;
            }
            else if (!CsvValidationRules.IsValidVatRate(vatRate))
            {
                errors.Add(new CsvValidationError
                {
                    Row = dataRowNumber,
                    Field = "VATRate",
                    Message = $"VATRate '{vatRate}' is not a valid Hungarian VAT rate. " +
                              $"Allowed values: {string.Join(", ", CsvValidationRules.ValidVatRates)}."
                });
                rowHasError = true;
            }

            if (!rowHasError)
            {
                seenInvoiceNumbers.Add(invoiceNumber);
                rows.Add(new InvoiceRow
                {
                    InvoiceNumber = invoiceNumber,
                    NetAmount = netAmount,
                    VatRate = vatRate
                });
            }
        }

        return new ParseResult { Rows = rows, Errors = errors };
    }
}
