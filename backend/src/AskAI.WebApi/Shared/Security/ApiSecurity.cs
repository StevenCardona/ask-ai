using AskAI.Application.Audio.UseCases.TranscribeAudio;
using AskAI.Application.Documents.UseCases.UploadDocuments;
using AskAI.WebApi.Shared.Auth;

namespace AskAI.WebApi.Shared.Security;

/// <summary>
/// Every security setting of the API in one place, in the order it runs. Each protection is explained, with its OWASP
/// reference, in docs/context/bc/security.md.
/// </summary>
public static class ApiSecurity
{
    /// <summary>Server limits, cookie authentication, rate limits and CORS.</summary>
    public static WebApplicationBuilder AddApiSecurity(this WebApplicationBuilder builder)
    {
        // A04 / A05: 1 MB bodies by default (file routes get their own limit in UseApiSecurity) and no "Server" banner.
        builder.WebHost.ConfigureKestrel(kestrelOptions =>
        {
            kestrelOptions.Limits.MaxRequestBodySize = RequestBodyLimits.DefaultMaxBodyBytes;
            kestrelOptions.AddServerHeader = false;
        });

        // A01 / A02 / A07: cookie session checked against the database on every request; Secure cookie outside development.
        builder.Services.AddCookieAuth(builder.Environment.IsDevelopment());

        // A04 / LLM10: per-IP login limit, per-user chat, upload and dictation limits.
        var rateLimitSettings = builder.Configuration.GetSection("RateLimits").Get<RateLimitSettings>() ?? new RateLimitSettings();
        builder.Services.AddRequestRateLimits(rateLimitSettings);

        // A05: CORS stays closed unless the frontend origin is configured (in development the Vite proxy makes it same-origin).
        var allowedCorsOrigins = GetAllowedCorsOrigins(builder.Configuration);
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

        return builder;
    }

    /// <summary>Error handling, HTTPS, headers, body limits, CORS, authentication, authorization and rate limiting.</summary>
    public static WebApplication UseApiSecurity(this WebApplication app)
    {
        // A05: requests the server itself rejects (for example a body over the limit → 413) keep their status;
        // anything else is a 500 ProblemDetails without details.
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            StatusCodeSelector = exception =>
            {
                return exception is BadHttpRequestException badRequest ? badRequest.StatusCode : StatusCodes.Status500InternalServerError;
            }
        });
        app.UseStatusCodePages();

        // A02: HTTPS only outside development (HSTS tells browsers to never try plain HTTP again).
        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        // A05: hardening headers on every response.
        app.UseSecurityHeaders();

        // A04: the two routes that receive files get a larger body limit than the 1 MB default.
        var uploadSettings = app.Configuration.GetSection("Upload").Get<UploadSettings>() ?? new UploadSettings();
        var audioSettings = app.Configuration.GetSection("Audio").Get<AudioSettings>() ?? new AudioSettings();
        app.UseRouteBodyLimits(new Dictionary<string, long>
        {
            ["/api/documents"] = (uploadSettings.MaxSizeMb + 1) * 1024L * 1024L,
            ["/api/audio/transcribe"] = (audioSettings.MaxSizeMb + 1) * 1024L * 1024L
        });

        if (GetAllowedCorsOrigins(app.Configuration).Length > 0)
        {
            app.UseCors();
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        return app;
    }

    private static string[] GetAllowedCorsOrigins(IConfiguration configuration)
    {
        return configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    }
}
