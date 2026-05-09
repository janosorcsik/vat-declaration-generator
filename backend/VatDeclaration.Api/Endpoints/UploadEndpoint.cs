using Microsoft.AspNetCore.Mvc;
using VatDeclaration.Api.Services;

namespace VatDeclaration.Api.Endpoints;

public static class UploadEndpoint
{
    private static readonly string[] AllowedMimeTypes =
        ["text/csv", "application/vnd.ms-excel", "application/csv", "text/plain"];

    public static void MapUploadEndpoint(this WebApplication app)
    {
        app.MapPost("/api/upload", HandleUploadAsync)
           .DisableAntiforgery();
    }

    private static async Task<IResult> HandleUploadAsync(
        IFormFile file,
        ICsvParserService csvParser,
        IVatCalculatorService calculator,
        IConfiguration config,
        ILogger<Program> logger)
    {
        // --- File size check ---
        var maxFileSizeBytes = config.GetValue<long>("Upload:MaxFileSizeBytes", 5 * 1024 * 1024);
        if (file.Length > maxFileSizeBytes)
        {
            return Results.Problem(
                detail: $"File size {file.Length:N0} bytes exceeds the maximum allowed size of {maxFileSizeBytes:N0} bytes.",
                title: "File too large",
                statusCode: StatusCodes.Status400BadRequest);
        }

        // --- MIME type check ---
        var contentType = file.ContentType?.ToLowerInvariant() ?? string.Empty;
        if (!AllowedMimeTypes.Contains(contentType))
        {
            return Results.Problem(
                detail: $"File content type '{file.ContentType}' is not allowed. Only CSV files are accepted.",
                title: "Invalid file type",
                statusCode: StatusCodes.Status400BadRequest);
        }

        // --- Extension check (secondary guard) ---
        var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
        if (extension != ".csv")
        {
            return Results.Problem(
                detail: $"File extension '{extension}' is not allowed. Only .csv files are accepted.",
                title: "Invalid file extension",
                statusCode: StatusCodes.Status400BadRequest);
        }

        // --- Parse and validate ---
        try
        {
            await using var stream = file.OpenReadStream();
            var parseResult = await csvParser.ParseAsync(stream);

            if (parseResult.HasErrors)
            {
                var errorExtensions = new Dictionary<string, object?>
                {
                    ["errors"] = parseResult.Errors
                };

                return Results.Problem(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.21",
                    Title = "Validation failed",
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Detail = "One or more rows failed business validation.",
                    Extensions = errorExtensions
                });
            }

            var report = calculator.Calculate(parseResult.Rows);
            return Results.Ok(report);
        }
        catch (InvalidCsvFormatException ex)
        {
            return Results.Problem(
                detail: ex.Message,
                title: "Invalid CSV format",
                statusCode: StatusCodes.Status400BadRequest);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error processing file upload");
            return Results.Problem(
                detail: "An unexpected error occurred while processing the file.",
                title: "Internal server error",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
