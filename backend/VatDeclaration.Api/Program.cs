using VatDeclaration.Api.Endpoints;
using VatDeclaration.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// --- Services ---
builder.Services.AddScoped<ICsvParserService, CsvParserService>();
builder.Services.AddScoped<IVatCalculatorService, VatCalculatorService>();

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

// --- File upload size limits ---
var maxFileSizeBytes = builder.Configuration.GetValue<long>("Upload:MaxFileSizeBytes", 5 * 1024 * 1024);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = maxFileSizeBytes;
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = maxFileSizeBytes + 4096; // small overhead for form boundary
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
