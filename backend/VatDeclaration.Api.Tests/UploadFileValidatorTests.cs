using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using VatDeclaration.Api.Configuration;
using VatDeclaration.Api.Validation;

namespace VatDeclaration.Api.Tests;

public sealed class UploadFileValidatorTests
{
    private static UploadFileValidator CreateSut(long maxBytes = 5 * 1024 * 1024) =>
        new(Options.Create(new UploadOptions { MaxFileSizeBytes = maxBytes }));

    // Minimal IFormFile stub
    private static IFormFile MakeFile(
        string fileName = "test.csv",
        string contentType = "text/csv",
        long length = 100)
    {
        var file = Substitute.For<IFormFile>();
        file.FileName.Returns(fileName);
        file.ContentType.Returns(contentType);
        file.Length.Returns(length);
        return file;
    }

    // ─── Happy path ───────────────────────────────────────────────────────────

    [Theory]
    [InlineData("text/csv")]
    [InlineData("application/vnd.ms-excel")]
    [InlineData("application/csv")]
    [InlineData("text/plain")]
    public void Valid_file_with_allowed_mime_returns_null(string contentType)
    {
        var sut = CreateSut();
        var file = MakeFile(contentType: contentType);
        sut.Validate(file).Should().BeNull();
    }

    // ─── File size ────────────────────────────────────────────────────────────

    [Fact]
    public void File_exactly_at_limit_is_accepted()
    {
        var limit = 1024L;
        var sut = CreateSut(maxBytes: limit);
        var file = MakeFile(length: limit);
        sut.Validate(file).Should().BeNull();
    }

    [Fact]
    public void File_one_byte_over_limit_returns_error()
    {
        var limit = 1024L;
        var sut = CreateSut(maxBytes: limit);
        var file = MakeFile(length: limit + 1);

        var error = sut.Validate(file);

        error.Should().NotBeNull();
        error!.Title.Should().Be("File too large");
        error.Detail.Should().Contain("exceeds");
    }

    // ─── MIME type ────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("application/json")]
    [InlineData("application/octet-stream")]
    [InlineData("image/png")]
    [InlineData("")]
    public void Disallowed_mime_type_returns_error(string contentType)
    {
        var sut = CreateSut();
        var file = MakeFile(contentType: contentType);

        var error = sut.Validate(file);

        error.Should().NotBeNull();
        error!.Title.Should().Be("Invalid file type");
    }

    [Fact]
    public void Mime_type_check_is_case_insensitive()
    {
        var sut = CreateSut();
        var file = MakeFile(contentType: "TEXT/CSV");
        // TEXT/CSV lowercased = text/csv → allowed
        sut.Validate(file).Should().BeNull();
    }

    // ─── Extension ────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("malware.exe")]
    [InlineData("data.txt")]
    [InlineData("report.xlsx")]
    [InlineData("noextension")]
    public void Non_csv_extension_returns_error(string fileName)
    {
        var sut = CreateSut();
        var file = MakeFile(fileName: fileName);

        var error = sut.Validate(file);

        error.Should().NotBeNull();
        error!.Title.Should().Be("Invalid file extension");
    }

    [Fact]
    public void Extension_check_is_case_insensitive()
    {
        var sut = CreateSut();
        var file = MakeFile(fileName: "report.CSV");
        sut.Validate(file).Should().BeNull();
    }

    // ─── Guard ordering: size checked before MIME ─────────────────────────────

    [Fact]
    public void Oversized_file_with_bad_mime_reports_size_error_first()
    {
        var limit = 1024L;
        var sut = CreateSut(maxBytes: limit);
        var file = MakeFile(contentType: "application/json", length: limit + 1);

        var error = sut.Validate(file);

        error!.Title.Should().Be("File too large");
    }
}
