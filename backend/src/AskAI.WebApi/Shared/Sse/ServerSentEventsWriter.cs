using System.Text.Json;
using System.Text.Json.Serialization;

namespace AskAI.WebApi.Shared.Sse;

/// <summary>Writes Server-Sent Events ("event: name" + "data: json") and flushes each one, so the client sees it right away.</summary>
public sealed class ServerSentEventsWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly HttpResponse _response;

    private ServerSentEventsWriter(HttpResponse response)
    {
        _response = response;
    }

    /// <summary>Sends the SSE headers. After this the status code can no longer change.</summary>
    public static async Task<ServerSentEventsWriter> StartAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = "text/event-stream";
        response.Headers.CacheControl = "no-cache";
        await response.Body.FlushAsync(cancellationToken);

        return new ServerSentEventsWriter(response);
    }

    public async Task WriteAsync(string eventName, object data, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions);
        await _response.WriteAsync($"event: {eventName}\ndata: {json}\n\n", cancellationToken);
        await _response.Body.FlushAsync(cancellationToken);
    }
}
