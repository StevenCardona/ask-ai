using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AskAI.WebApi.Shared.Security;

/// <summary>
/// Request limits (OWASP A04 / LLM10): stop password guessing on login and keep one user from flooding the chat or the
/// uploads, which all compete for one GPU. Fixed windows, values from the "RateLimits" configuration section.
/// See docs/context/bc/security.md.
/// </summary>
public static class RateLimiting
{
    public const string LoginPolicy = "login";
    public const string ChatPolicy = "chat";
    public const string UploadPolicy = "upload";
    public const string TranscribePolicy = "transcribe";

    public static IServiceCollection AddRequestRateLimits(this IServiceCollection services, RateLimitSettings settings)
    {
        services.AddRateLimiter(options =>
        {
            // Login is anonymous, so it is limited per client IP; chat and upload per authenticated user.
            options.AddPolicy(LoginPolicy, httpContext =>
            {
                return CreateFixedWindowPartition(GetClientIp(httpContext), settings.Login);
            });
            options.AddPolicy(ChatPolicy, httpContext =>
            {
                return CreateFixedWindowPartition(GetUserKey(httpContext), settings.Chat);
            });
            options.AddPolicy(UploadPolicy, httpContext =>
            {
                return CreateFixedWindowPartition(GetUserKey(httpContext), settings.Upload);
            });
            options.AddPolicy(TranscribePolicy, httpContext =>
            {
                return CreateFixedWindowPartition(GetUserKey(httpContext), settings.Transcribe);
            });

            options.OnRejected = WriteTooManyRequestsAsync;
        });

        return services;
    }

    private static RateLimitPartition<string> CreateFixedWindowPartition(string partitionKey, RateLimitRule rule)
    {
        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ =>
        {
            return new FixedWindowRateLimiterOptions
            {
                PermitLimit = rule.PermitLimit,
                Window = TimeSpan.FromSeconds(rule.WindowSeconds),
                QueueLimit = 0
            };
        });
    }

    private static async ValueTask WriteTooManyRequestsAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
        }

        var logger = httpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Security");
        logger.LogWarning("Rate limit hit on {Method} {Path} by {Client}.", httpContext.Request.Method, httpContext.Request.Path, GetUserKey(httpContext));

        httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = "Hiciste demasiadas solicitudes seguidas. Espera un momento e intenta de nuevo."
        };
        problemDetails.Extensions["code"] = "request.rate_limited";

        await httpContext.Response.WriteAsJsonAsync(problemDetails, options: null, contentType: "application/problem+json", cancellationToken);
    }

    private static string GetUserKey(HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is not null)
        {
            return $"user:{userId}";
        }

        return GetClientIp(httpContext);
    }

    private static string GetClientIp(HttpContext httpContext)
    {
        return $"ip:{httpContext.Connection.RemoteIpAddress}";
    }
}

/// <summary>Configuration section "RateLimits".</summary>
public sealed class RateLimitSettings
{
    public RateLimitRule Login { get; set; } = new() { PermitLimit = 5, WindowSeconds = 60 };
    public RateLimitRule Chat { get; set; } = new() { PermitLimit = 20, WindowSeconds = 60 };
    public RateLimitRule Upload { get; set; } = new() { PermitLimit = 10, WindowSeconds = 600 };

    /// <summary>Dictation sends one small request per phrase, so its limit is higher.</summary>
    public RateLimitRule Transcribe { get; set; } = new() { PermitLimit = 60, WindowSeconds = 60 };
}

/// <summary>At most <see cref="PermitLimit"/> requests every <see cref="WindowSeconds"/> seconds.</summary>
public sealed class RateLimitRule
{
    public int PermitLimit { get; set; }
    public int WindowSeconds { get; set; }
}
