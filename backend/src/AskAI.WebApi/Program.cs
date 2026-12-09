using AskAI.Database;
using AskAI.Database.Users;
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

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthChecks("/health");

app.Run();
