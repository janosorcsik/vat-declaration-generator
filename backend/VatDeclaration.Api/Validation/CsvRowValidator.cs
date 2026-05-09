using System.Globalization;
using VatDeclaration.Api.Models;

namespace VatDeclaration.Api.Validation;

public interface ICsvRowValidator
{
    /// <summary>
    /// Validates a single raw CSV row. Returns a list of errors (empty on success).
    /// </summary>
    IReadOnlyList<CsvValidationError> Validate(
        int csvLineNumber,
        string rawInvoiceNumber,
        string rawNetAmount,
        string rawVatRate,
        HashSet<string> seenInvoiceNumbers,
        out InvoiceRow? validRow);
}

public sealed class CsvRowValidator : ICsvRowValidator
{
    public IReadOnlyList<CsvValidationError> Validate(
        int csvLineNumber,
        string rawInvoiceNumber,
        string rawNetAmount,
        string rawVatRate,
        HashSet<string> seenInvoiceNumbers,
        out InvoiceRow? validRow)
    {
        validRow = null;
        var errors = new List<CsvValidationError>();

        var invoiceNumber = rawInvoiceNumber.Trim();

        // --- InvoiceNumber ---
        if (string.IsNullOrWhiteSpace(invoiceNumber))
        {
            errors.Add(new CsvValidationError
            {
                Row = csvLineNumber,
                Field = "InvoiceNumber",
                Message = "InvoiceNumber is required and cannot be empty."
            });
        }
        else if (seenInvoiceNumbers.Contains(invoiceNumber))
        {
            errors.Add(new CsvValidationError
            {
                Row = csvLineNumber,
                Field = "InvoiceNumber",
                Message = $"Duplicate invoice number '{invoiceNumber}'."
            });
        }

        // --- NetAmount ---
        decimal netAmount = 0;
        if (!decimal.TryParse(rawNetAmount, NumberStyles.Any, CultureInfo.InvariantCulture, out netAmount))
        {
            errors.Add(new CsvValidationError
            {
                Row = csvLineNumber,
                Field = "NetAmount",
                Message = $"NetAmount '{rawNetAmount}' is not a valid decimal number."
            });
        }
        else if (netAmount <= 0)
        {
            errors.Add(new CsvValidationError
            {
                Row = csvLineNumber,
                Field = "NetAmount",
                Message = $"NetAmount must be greater than zero. Got: {netAmount}."
            });
        }

        // --- VATRate ---
        int vatRate = 0;
        if (!int.TryParse(rawVatRate, out vatRate))
        {
            errors.Add(new CsvValidationError
            {
                Row = csvLineNumber,
                Field = "VATRate",
                Message = $"VATRate '{rawVatRate}' is not a valid integer."
            });
        }
        else if (!CsvValidationRules.IsValidVatRate(vatRate))
        {
            errors.Add(new CsvValidationError
            {
                Row = csvLineNumber,
                Field = "VATRate",
                Message = $"VATRate '{vatRate}' is not a valid Hungarian VAT rate. " +
                          $"Allowed values: {string.Join(", ", CsvValidationRules.ValidVatRates)}."
            });
        }

        if (errors.Count == 0)
        {
            seenInvoiceNumbers.Add(invoiceNumber);
            validRow = new InvoiceRow
            {
                InvoiceNumber = invoiceNumber,
                NetAmount = netAmount,
                VatRate = vatRate
            };
        }

        return errors;
    }
}
