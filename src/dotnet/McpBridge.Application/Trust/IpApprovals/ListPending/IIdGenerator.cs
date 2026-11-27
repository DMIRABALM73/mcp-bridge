namespace McpBridge.Application.Trust.IpApprovals.ListPending;

public interface IIdGenerator
{
    public string NewId(string prefix);
}
