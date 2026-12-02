using System.Text.Json;
using McpBridge.Domain.Messaging.Lem;

// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Application.Messaging.Lem.MapMcpMessage;

public sealed record McpClassification(LemKind Kind, string? JsonRpcId, string? Method);

/// <summary>
/// Reads only the JSON-RPC <c>id</c> and <c>method</c> of an MCP message to pick its LEM kind (FR-005-03, 04).
/// The payload bytes are never rewritten.
/// </summary>
public static class McpMessageClassifier
{
    // TODO(B-1): untrusted input can throw; id null reads as a request; trailing data is accepted. Return a Result.
    public static McpClassification Classify(ReadOnlySpan<byte> jsonRpc)
    {
        var reader = new Utf8JsonReader(jsonRpc, new JsonReaderOptions { MaxDepth = 64 });
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        // TODO(C-10): use var (IDE0007).
        string? id = root.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
        string? method = root.TryGetProperty("method", out var mEl) && mEl.ValueKind == JsonValueKind.String ? mEl.GetString() : null;

        var kind = (id, method) switch
        {
            (not null, not null) => LemKind.Request,
            (not null, null) => LemKind.Response,
            (null, "notifications/progress") => LemKind.StreamDelta,
            (null, "notifications/cancelled") => LemKind.Cancel,
            (null, not null) => LemKind.Notification,
            _ => LemKind.Unspecified,
        };
        return new McpClassification(kind, id, method);
    }
}
