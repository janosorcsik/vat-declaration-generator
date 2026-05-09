using VatDeclaration.Api.Configuration;
using VatDeclaration.Api.Endpoints;
using VatDeclaration.Api.Services;
using VatDeclaration.Api.Validation;

var builder = WebApplication.CreateBuilder(args);

// --- Options ---
builder.Services.Configure<UploadOptions>(
    builder.Configuration.GetSection(UploadOptions.SectionName));

// --- Services ---
builder.Services.AddScoped<ICsvRowValidator, CsvRowValidator>();
builder.Services.AddScoped<ICsvParserService, CsvParserService>();
builder.Services.AddScoped<IVatCalculatorService, VatCalculatorService>();
builder.Services.AddScoped<IUploadFileValidator, UploadFileValidator>();

// --- ProblemDetails ---
builder.Services.AddProblemDetails();

// --- CORS ---
var allowedOrigin = builder.Configuration["Cors:AllowedOrigin"]
    ?? throw new InvalidOperationException("Cors:AllowedOrigin configuration is required.");

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigin)
              .WithMethods("POST")
              .WithHeaders("Content-Type")
              .DisallowCredentials();
    });
});

// --- File upload size limits (single source of truth via UploadOptions) ---
var uploadOptions = builder.Configuration
    .GetSection(UploadOptions.SectionName)
    .Get<UploadOptions>() ?? new UploadOptions();

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = uploadOptions.MaxFileSizeBytes;
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = uploadOptions.MaxFileSizeBytes + 4096; // boundary overhead
});

var app = builder.Build();

// --- Security headers middleware ---
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});

// --- Exception handler (produces ProblemDetails for unhandled exceptions) ---
app.UseExceptionHandler();
app.UseStatusCodePages();

// --- CORS must come before routing ---
app.UseCors("Frontend");

// --- Endpoints ---
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapUploadEndpoint();

app.Run();
