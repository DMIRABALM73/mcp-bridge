using McpBridge.SharedKernel.Errors;

namespace McpBridge.SharedKernel.Results;

/// <summary>A business or protocol error. Protocol errors carry a <see cref="ProtocolErrorCode"/>.</summary>
public sealed record ErrorInfo(string Code, string Message, ProtocolErrorCode Protocol = ProtocolErrorCode.Unspecified)
{
    public static ErrorInfo Validation(string code, string message) => new(code, message);

    public static ErrorInfo FromProtocol(ProtocolErrorCode code, string message) => new(code.ToString(), message, code);
}
