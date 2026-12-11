using Microsoft.AspNetCore.Http.Features;

namespace AskAI.WebApi.Shared.Security;

/// <summary>
/// Request body limits (OWASP A04). Kestrel allows 1 MB by default for every request (questions, logins, edits are tiny);
/// only the PDF upload gets the larger limit from "Upload:MaxSizeMb". Bigger bodies are cut with 413 before they are read.
/// See docs/context/bc/security.md.
/// </summary>
public static class RequestBodyLimits
{
    public const long DefaultMaxBodyBytes = 1024 * 1024;

    public static IApplicationBuilder UseUploadBodyLimit(this IApplicationBuilder app, long uploadMaxBodyBytes)
    {
        return app.Use(async (context, next) =>
        {
            var isDocumentUpload = HttpMethods.IsPost(context.Request.Method)
                && context.Request.Path.Equals("/api/documents", StringComparison.OrdinalIgnoreCase);

            var bodySizeFeature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (isDocumentUpload && bodySizeFeature is not null && !bodySizeFeature.IsReadOnly)
            {
                bodySizeFeature.MaxRequestBodySize = uploadMaxBodyBytes;
            }

            await next();
        });
    }
}
