// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Domain.Messaging.Lem;

/// <summary>Numeric values match <c>mcpbridge.v1.LemKind</c>.</summary>
public enum LemKind { Unspecified = 0, Request = 1, Response = 2, Notification = 3, StreamDelta = 4, Cancel = 5 }

// TODO(C-9): no references; link to a task or delete.
/// <summary>Sealed header of a LEM (spec 005). Lives inside the E2E envelope only.</summary>
public sealed record LemEnvelope(
    LemKind Kind,
    string MessageId,
    string? CorrelationId,
    uint PayloadCrc32C,
    uint? RequestCrc32C,
    string ContentType = "application/mcp+json",
    uint? TtlMs = null);
