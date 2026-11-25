namespace McpBridge.Domain.Messaging.Lem;

/// <summary>Numeric values match <c>mcpbridge.v1.LemKind</c>.</summary>
public enum LemKind { Unspecified = 0, Request = 1, Response = 2, Notification = 3, StreamDelta = 4, Cancel = 5 }

/// <summary>Sealed header of a LEM (spec 005). Lives inside the E2E envelope only.</summary>
public sealed record LemEnvelope(
    LemKind Kind,
    string MessageId,
    string? CorrelationId,
    uint PayloadCrc32C,
    uint? RequestCrc32C,
    string ContentType = "application/mcp+json",
    uint? TtlMs = null);
