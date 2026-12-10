using System.Text.Json.Serialization;
using AskAI.Application;
using AskAI.Database;
using AskAI.Database.Users;
using AskAI.WebApi.Shared.Auth;
using Scalar.AspNetCore;
using Serilog;

// Local secrets: loads the repo-root .env when it exists (it is gitignored, so never in production).
DotNetEnv.Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

var databaseConnection = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Missing configuration 'ConnectionStrings:Database'.");

builder.Services.AddSerilog(logger => logger
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.Console()
    .WriteTo.File("logs/askai-.log", rollingInterval: RollingInterval.Day));

builder.Services.AddDatabase(databaseConnection);
builder.Services.AddApplication();
builder.Services.AddCookieAuth();
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddNpgSql(databaseConnection, name: "database");

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<UserSeeder>().SeedAsync(
        admin: app.Configuration.GetSection("Seed:Admin").Get<SeedUser>(),
        user: app.Configuration.GetSection("Seed:User").Get<SeedUser>());
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();
