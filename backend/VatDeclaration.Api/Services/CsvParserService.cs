using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using VatDeclaration.Api.Core;
using VatDeclaration.Api.Models;
using VatDeclaration.Api.Validation;

namespace VatDeclaration.Api.Services;

public interface ICsvParserService
{
    /// <summary>
    /// Parses a CSV stream and validates all rows.
    /// Returns <see cref="Result{T}.Success"/> with the parsed rows on success,
    /// or <see cref="Result{T}.Failure"/> with a list of validation errors on any
    /// content problem (empty file, wrong headers, row-level errors).
    /// </summary>
    Task<Result<IReadOnlyList<InvoiceRow>>> ParseAsync(Stream stream);
}

public sealed class CsvParserService : ICsvParserService
{
    private readonly ICsvRowValidator _rowValidator;

    public CsvParserService(ICsvRowValidator rowValidator)
    {
        _rowValidator = rowValidator;
    }

    public async Task<Result<IReadOnlyList<InvoiceRow>>> ParseAsync(Stream stream)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            TrimOptions = TrimOptions.Trim,
            // MissingFieldFound = null: CsvHelper won't throw on a missing column;
            // GetField returns null which downstream validation turns into a helpful error.
            MissingFieldFound = null,
            BadDataFound = context =>
                throw new InvalidOperationException(
                    $"Malformed CSV data at line {context.Context?.Parser?.Row}: {context.RawRecord?.Trim()}")
        };

        using var reader = new StreamReader(stream, leaveOpen: true);
        using var csv = new CsvReader(reader, config);

        // --- Empty file check ---
        if (!await csv.ReadAsync())
        {
            return Result<IReadOnlyList<InvoiceRow>>.Failure(
            [
                new CsvValidationError
                {
                    Row = 0,
                    Field = "File",
                    Message = "The CSV file is empty."
                }
            ]);
        }

        csv.ReadHeader();

        // --- Header validation ---
        var headers = csv.HeaderRecord ?? [];
        if (!CsvValidationRules.AreHeadersValid(headers))
        {
            return Result<IReadOnlyList<InvoiceRow>>.Failure(
            [
                new CsvValidationError
                {
                    Row = 0,
                    Field = "File",
                    Message = $"CSV is missing required headers. Expected: {string.Join(", ", CsvValidationRules.RequiredHeaders)}. " +
                              $"Found: {string.Join(", ", headers)}"
                }
            ]);
        }

        var rows = new List<InvoiceRow>();
        var errors = new List<CsvValidationError>();
        var seenInvoiceNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // csvLineNumber tracks the actual CSV line (1 = header, 2 = first data row, …)
        var csvLineNumber = 1;

        while (await csv.ReadAsync())
        {
            csvLineNumber++;

            var rawInvoiceNumber = csv.GetField("InvoiceNumber") ?? string.Empty;
            var rawNetAmount     = csv.GetField("NetAmount")     ?? string.Empty;
            var rawVatRate       = csv.GetField("VATRate")       ?? string.Empty;

            var rowErrors = _rowValidator.Validate(
                csvLineNumber,
                rawInvoiceNumber,
                rawNetAmount,
                rawVatRate,
                seenInvoiceNumbers,
                out var validRow);

            if (rowErrors.Count > 0)
                errors.AddRange(rowErrors);
            else if (validRow is not null)
                rows.Add(validRow);
        }

        return errors.Count > 0
            ? Result<IReadOnlyList<InvoiceRow>>.Failure(errors)
            : Result<IReadOnlyList<InvoiceRow>>.Success(rows);
    }
}
