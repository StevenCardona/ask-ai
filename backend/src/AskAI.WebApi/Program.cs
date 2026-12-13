using System.Text.Json.Serialization;
using AskAI.Application;
using AskAI.Application.Audio.UseCases.TranscribeAudio;
using AskAI.Application.Documents.UseCases.CleanUpIncompleteUploads;
using AskAI.Application.Documents.UseCases.UploadDocuments;
using AskAI.Application.Shared.Models;
using AskAI.Database;
using AskAI.Database.Users;
using AskAI.Infrastructure;
using AskAI.Infrastructure.Chat;
using AskAI.Infrastructure.Documents;
using AskAI.Infrastructure.Shared.Ai;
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
var aiSettings = builder.Configuration.GetSection("Ai").Get<AiSettings>() ?? new AiSettings();

builder.Services.AddSerilog(loggerConfiguration =>
{
    loggerConfiguration
        .ReadFrom.Configuration(builder.Configuration)
        .WriteTo.Console()
        .WriteTo.File("logs/askai-.log", rollingInterval: RollingInterval.Day);
});

// Layers (docs/context/bc/architecture.md) and the configuration sections they read.
builder.Services.AddDatabase(databaseConnectionString);
builder.Services.AddInfrastructure(uploadsPath, vectorsPath, aiSettings);
builder.Services.AddApplication();
builder.Services.Configure<UploadSettings>(builder.Configuration.GetSection("Upload"));
builder.Services.Configure<AudioSettings>(builder.Configuration.GetSection("Audio"));
builder.Services.Configure<SecuritySettings>(builder.Configuration.GetSection("Security"));
builder.Services.Configure<AssistantSettings>(builder.Configuration.GetSection("Assistant"));

// Security (docs/context/bc/security.md): body limits, cookie auth, rate limits, CORS.
builder.AddApiSecurity();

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

app.UseSerilogRequestLogging();

// Error handling, HTTPS, security headers, body limits, CORS, authentication, authorization, rate limiting.
app.UseApiSecurity();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();
