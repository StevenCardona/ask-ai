using System.Text.Json.Serialization;
using AskAI.Application;
using AskAI.Application.Audio.UseCases.TranscribeAudio;
using AskAI.Application.Documents.UseCases.CleanUpIncompleteUploads;
using AskAI.Application.Documents.UseCases.UploadDocuments;
using AskAI.Database;
using AskAI.Database.Users;
using AskAI.Infrastructure;
using AskAI.Infrastructure.Chat;
using AskAI.Infrastructure.Documents;
using AskAI.Infrastructure.Shared.Ai;
using AskAI.Application.Shared.Models;
using AskAI.WebApi.Shared.Auth;
using AskAI.WebApi.Shared.Security;
using Scalar.AspNetCore;
using Serilog;

// Local secrets: loads the repo-root .env when it exists (it is gitignored, so never in production).
DotNetEnv.Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// Everything that shapes the assistant (prompts, tone, style, limits) lives in assistant.json and reloads on change.
builder.Configuration.AddJsonFile("assistant.json", optional: false, reloadOnChange: true);

var databaseConnectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Missing configuration 'ConnectionStrings:Database'.");
var uploadsPath = builder.Configuration["Paths:Uploads"]
    ?? throw new InvalidOperationException("Missing configuration 'Paths:Uploads'.");
var vectorsPath = builder.Configuration["Paths:Vectors"]
    ?? throw new InvalidOperationException("Missing configuration 'Paths:Vectors'.");
var uploadSettings = builder.Configuration.GetSection("Upload").Get<UploadSettings>() ?? new UploadSettings();
var aiSettings = builder.Configuration.GetSection("Ai").Get<AiSettings>() ?? new AiSettings();
var rateLimitSettings = builder.Configuration.GetSection("RateLimits").Get<RateLimitSettings>() ?? new RateLimitSettings();
var allowedCorsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var isDevelopment = builder.Environment.IsDevelopment();

// Security (docs/context/bc/security.md): 1 MB bodies by default (uploads get their own limit below) and no "Server" banner.
builder.WebHost.ConfigureKestrel(kestrelOptions =>
{
    kestrelOptions.Limits.MaxRequestBodySize = RequestBodyLimits.DefaultMaxBodyBytes;
    kestrelOptions.AddServerHeader = false;
});
var audioSettings = builder.Configuration.GetSection("Audio").Get<AudioSettings>() ?? new AudioSettings();
var largerBodyLimits = new Dictionary<string, long>
{
    ["/api/documents"] = (uploadSettings.MaxSizeMb + 1) * 1024L * 1024L,
    ["/api/audio/transcribe"] = (audioSettings.MaxSizeMb + 1) * 1024L * 1024L
};

builder.Services.AddSerilog(loggerConfiguration =>
{
    loggerConfiguration
        .ReadFrom.Configuration(builder.Configuration)
        .WriteTo.Console()
        .WriteTo.File("logs/askai-.log", rollingInterval: RollingInterval.Day);
});

builder.Services.AddDatabase(databaseConnectionString);
builder.Services.AddInfrastructure(uploadsPath, vectorsPath, aiSettings);
builder.Services.AddApplication();
builder.Services.Configure<UploadSettings>(builder.Configuration.GetSection("Upload"));
builder.Services.Configure<AssistantSettings>(builder.Configuration.GetSection("Assistant"));
builder.Services.Configure<SecuritySettings>(builder.Configuration.GetSection("Security"));
builder.Services.Configure<AudioSettings>(builder.Configuration.GetSection("Audio"));
builder.Services.AddCookieAuth(isDevelopment);
builder.Services.AddRequestRateLimits(rateLimitSettings);

// CORS stays closed unless the frontend origin is configured (in development the Vite proxy makes it same-origin).
if (allowedCorsOrigins.Length > 0)
{
    builder.Services.AddCors(corsOptions =>
    {
        corsOptions.AddDefaultPolicy(corsPolicy =>
        {
            corsPolicy.WithOrigins(allowedCorsOrigins).AllowCredentials().AllowAnyHeader().AllowAnyMethod();
        });
    });
}
builder.Services.AddControllers()
    .AddJsonOptions(jsonOptions =>
    {
        jsonOptions.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddNpgSql(databaseConnectionString, name: "database");

var app = builder.Build();

await using (var startupScope = app.Services.CreateAsyncScope())
{
    var userSeeder = startupScope.ServiceProvider.GetRequiredService<UserSeeder>();
    await userSeeder.SeedAsync(
        adminSeed: app.Configuration.GetSection("Seed:Admin").Get<SeedUser>(),
        userSeed: app.Configuration.GetSection("Seed:User").Get<SeedUser>());

    // Load the AI models and the document index now (once), so the first request does not pay for it.
    startupScope.ServiceProvider.GetRequiredService<AiModels>();
    startupScope.ServiceProvider.GetRequiredService<IDocumentIndex>();

    // Remove what an interrupted upload left behind (file and vectors without a row).
    var cleanUpIncompleteUploadsUseCase = startupScope.ServiceProvider.GetRequiredService<CleanUpIncompleteUploadsUseCase>();
    await cleanUpIncompleteUploadsUseCase.ExecuteAsync(CancellationToken.None);
}

// Bad requests rejected by the server itself (for example a body over the limit → 413) keep their own status;
// anything else is a 500 without details (OWASP A05).
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception =>
    {
        return exception is BadHttpRequestException badRequest ? badRequest.StatusCode : StatusCodes.Status500InternalServerError;
    }
});
app.UseStatusCodePages();

if (!isDevelopment)
{
    // OWASP A02: HTTPS only outside development (HSTS tells browsers to never try plain HTTP again).
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseSecurityHeaders();
app.UseRouteBodyLimits(largerBodyLimits);
app.UseSerilogRequestLogging();

if (allowedCorsOrigins.Length > 0)
{
    app.UseCors();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();
