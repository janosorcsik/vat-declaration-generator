namespace VatDeclaration.Api.Validation;

public static class CsvValidationRules
{
    public static readonly int[] ValidVatRates = [0, 5, 18, 27];

    public static readonly string[] RequiredHeaders =
        ["InvoiceNumber", "NetAmount", "VATRate"];

    public static bool IsValidVatRate(int rate) =>
        Array.IndexOf(ValidVatRates, rate) >= 0;

    public static bool AreHeadersValid(IEnumerable<string> headers)
    {
        var headerSet = new HashSet<string>(headers, StringComparer.OrdinalIgnoreCase);
        return RequiredHeaders.All(h => headerSet.Contains(h));
    }
}
