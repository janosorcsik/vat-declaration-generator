using Microsoft.Extensions.Options;
using VatDeclaration.Api.Configuration;

namespace VatDeclaration.Api.Validation;

public sealed record FileValidationError(string Title, string Detail);

public interface IUploadFileValidator
{
    /// <summary>
    /// Validates the uploaded file's size, MIME type, and extension.
    /// Returns null on success, or a <see cref="FileValidationError"/> describing the problem.
    /// </summary>
    FileValidationError? Validate(IFormFile file);
}

public sealed class UploadFileValidator : IUploadFileValidator
{
    // text/plain is intentionally included: some browsers report CSV files with
    // this MIME type. The .csv extension check acts as a secondary guard.
    private static readonly string[] AllowedMimeTypes =
        ["text/csv", "application/vnd.ms-excel", "application/csv", "text/plain"];

    private readonly UploadOptions _options;

    public UploadFileValidator(IOptions<UploadOptions> options)
    {
        _options = options.Value;
    }

    public FileValidationError? Validate(IFormFile file)
    {
        if (file.Length > _options.MaxFileSizeBytes)
        {
            return new FileValidationError(
                Title: "File too large",
                Detail: $"File size {file.Length:N0} bytes exceeds the maximum allowed size of {_options.MaxFileSizeBytes:N0} bytes.");
        }

        var contentType = file.ContentType?.ToLowerInvariant() ?? string.Empty;
        if (!AllowedMimeTypes.Contains(contentType))
        {
            return new FileValidationError(
                Title: "Invalid file type",
                Detail: $"File content type '{file.ContentType}' is not allowed. Only CSV files are accepted.");
        }

        var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
        if (extension != ".csv")
        {
            return new FileValidationError(
                Title: "Invalid file extension",
                Detail: $"File extension '{extension}' is not allowed. Only .csv files are accepted.");
        }

        return null;
    }
}
