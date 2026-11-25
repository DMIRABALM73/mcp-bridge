using McpBridge.SharedKernel.Errors;

namespace McpBridge.SharedKernel.Results;

/// <summary>A business or protocol error. Protocol errors carry a <see cref="ProtocolErrorCode"/>.</summary>
public sealed record Error(string Code, string Message, ProtocolErrorCode Protocol = ProtocolErrorCode.Unspecified)
{
    public static Error Validation(string code, string message) => new(code, message);

    public static Error FromProtocol(ProtocolErrorCode code, string message) => new(code.ToString(), message, code);
}
