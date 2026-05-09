using Microsoft.AspNetCore.Mvc;
using VatDeclaration.Api.Services;
using VatDeclaration.Api.Validation;

namespace VatDeclaration.Api.Endpoints;

public static class UploadEndpoint
{
    public static void MapUploadEndpoint(this WebApplication app)
    {
        app.MapPost("/api/upload", HandleUploadAsync)
           // DisableAntiforgery is required for multipart/form-data uploads in
           // .NET 8+ minimal APIs; antiforgery tokens are not applicable here.
           .DisableAntiforgery();
    }

    private static async Task<IResult> HandleUploadAsync(
        IFormFile file,
        IUploadFileValidator fileValidator,
        ICsvParserService csvParser,
        IVatCalculatorService calculator,
        ILogger<Program> logger)
    {
        // --- File guards (size, MIME, extension) → 400 ---
        var fileError = fileValidator.Validate(file);
        if (fileError is not null)
        {
            return Results.Problem(
                detail: fileError.Detail,
                title: fileError.Title,
                statusCode: StatusCodes.Status400BadRequest);
        }

        // --- Parse + validate CSV content → 422 on any content problem ---
        await using var stream = file.OpenReadStream();
        var parseResult = await csvParser.ParseAsync(stream);

        if (!parseResult.IsSuccess)
        {
            logger.LogWarning("CSV validation failed for file '{FileName}' with {ErrorCount} error(s).",
                file.FileName, parseResult.Errors.Count);

            return Results.Problem(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.21",
                Title = "Validation failed",
                Status = StatusCodes.Status422UnprocessableEntity,
                Detail = "One or more rows failed business validation.",
                Extensions = new Dictionary<string, object?>
                {
                    ["errors"] = parseResult.Errors
                }
            });
        }

        // --- Calculate and return report → 200 ---
        var report = calculator.Calculate(parseResult.Value!);

        logger.LogInformation("Successfully processed file '{FileName}': {RowCount} row(s), {GroupCount} VAT group(s).",
            file.FileName, parseResult.Value!.Count, report.Groups.Count);

        return Results.Ok(report);
    }
}
