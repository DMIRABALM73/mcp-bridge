namespace McpBridge.Application.Operations.Ports;

// TODO(SEC-08): no signature or hash chain is passed or produced; Constitution IV requires a signed audit entry.
/// <summary>Records a signed operator decision (implemented by Infrastructure; spec 006/007).</summary>
public interface IAuditLog
{
    public Task RecordAsync(string operatorId, string action, string target, string from, string detail, CancellationToken cancellationToken);
}
