namespace VatDeclaration.Api.Configuration;

public sealed class UploadOptions
{
    public const string SectionName = "Upload";

    /// <summary>Maximum allowed upload file size in bytes. Default: 5 MB.</summary>
    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;
}
