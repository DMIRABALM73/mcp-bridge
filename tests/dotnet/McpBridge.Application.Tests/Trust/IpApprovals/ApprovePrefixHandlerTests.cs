using System.Net;
using McpBridge.Application.Operations.Ports;
using McpBridge.Application.Trust.IpApprovals.ApprovePrefix;
using McpBridge.Application.Trust.Ports;
using McpBridge.Domain.Trust.IpApprovals;
using McpBridge.SharedKernel.Identity;
using McpBridge.SharedKernel.Time;

namespace McpBridge.Application.Tests.Trust.IpApprovals;

// TODO(L-14): move under Trust/IpApprovals/ApprovePrefix/.
// TODO(C-11): use properties in fakes and the interface parameter name cancellationToken.
public class ApprovePrefixHandlerTests
{
    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow { get; } = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class Repo : IIpApprovalRepository
    {
        public IpApproval? Item;
        public Task<IpApproval?> FindAsync(ApprovalId id, CancellationToken ct) => Task.FromResult(Item?.Id == id ? Item : null);
        public Task<IpApproval?> FindCoveringAsync(NodeId node, IPAddress address, CancellationToken ct) => Task.FromResult<IpApproval?>(null);
        public Task<IReadOnlyList<IpApproval>> ListPendingAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<IpApproval>>([]);
        public Task<int> CountPendingAsync(IpPrefix? prefix, CancellationToken ct) => Task.FromResult(0);
        public Task SaveAsync(IpApproval approval, CancellationToken ct) { Item = approval; return Task.CompletedTask; }
    }

    private sealed class Audit : IAuditLog
    {
        public readonly List<string> Entries = [];
        public Task RecordAsync(string operatorId, string action, string target, string from, string detail, CancellationToken ct)
        {
            Entries.Add($"{operatorId}:{action}:{target}");
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task ApprovesWithWiderPrefixAndAudits()
    {
        var clock = new FixedClock();
        var repo = new Repo { Item = IpApproval.Request(new ApprovalId("ap_1"), new NodeId("home"), IpPrefix.Parse("2001:db8:abcd:1234::5").Value, clock.UtcNow) };
        var audit = new Audit();
        var handler = new ApprovePrefixHandler(repo, audit, clock, TimeSpan.FromDays(30));

        var result = await handler.HandleAsync(new ApprovePrefixCommand("ap_1", "op_1", "cli", PrefixLength: 56), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("2001:db8:abcd:1200::/56", repo.Item!.Prefix.ToString());
        Assert.Single(audit.Entries);
    }

    [Fact]
    public async Task UnknownItemFails()
    {
        var handler = new ApprovePrefixHandler(new Repo(), new Audit(), new FixedClock(), TimeSpan.FromDays(30));
        Assert.True((await handler.HandleAsync(new ApprovePrefixCommand("nope", "op_1", "cli"), CancellationToken.None)).IsFailure);
    }
}
