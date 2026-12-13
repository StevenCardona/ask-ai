namespace AskAI.WebApi.Shared.Security;

/// <summary>
/// Hardening headers on every response (OWASP A05). The API only returns JSON and SSE, so the browser is told to run
/// nothing, embed nothing and send no referrer. The Scalar docs page (Development only) keeps its own scripts.
/// See docs/context/bc/security.md.
/// </summary>
public static class SecurityHeaders
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "no-referrer";

                if (!context.Request.Path.StartsWithSegments("/scalar"))
                {
                    headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
                }

                return Task.CompletedTask;
            });

            await next();
        });
    }
}
