using Microsoft.AspNetCore.Http.Features;

namespace AskAI.WebApi.Shared.Security;

/// <summary>
/// Request body limits (OWASP A04). Kestrel allows 1 MB by default for every request (questions, logins, edits are tiny);
/// only the routes that receive files get a larger limit: the PDF upload ("Upload:MaxSizeMb") and voice dictation
/// ("Audio:MaxSizeMb"). Bigger bodies are cut with 413 before they are read. See docs/context/bc/security.md.
/// </summary>
public static class RequestBodyLimits
{
    public const long DefaultMaxBodyBytes = 1024 * 1024;

    /// <summary>Gives the listed POST routes ("maxBodyBytesByPostPath": path → bytes) their own body limit.</summary>
    public static IApplicationBuilder UseRouteBodyLimits(this IApplicationBuilder app, IReadOnlyDictionary<string, long> maxBodyBytesByPostPath)
    {
        return app.Use(async (context, next) =>
        {
            var bodySizeFeature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            var requestPath = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;

            if (HttpMethods.IsPost(context.Request.Method)
                && maxBodyBytesByPostPath.TryGetValue(requestPath, out var maxBodyBytes)
                && bodySizeFeature is not null
                && !bodySizeFeature.IsReadOnly)
            {
                bodySizeFeature.MaxRequestBodySize = maxBodyBytes;
            }

            await next();
        });
    }
}
