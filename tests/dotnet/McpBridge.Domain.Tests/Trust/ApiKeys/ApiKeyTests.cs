using McpBridge.Domain.Trust.ApiKeys;
using McpBridge.SharedKernel.Identity;

namespace McpBridge.Domain.Tests.Trust.ApiKeys;

public class ApiKeyTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private static ApiKey Issue(int existing = 0) =>
        ApiKey.Issue(new ApiKeyId("ak_1"), new NodeId("home"), new byte[32], ApiKeyScope.Connect | ApiKeyScope.Publish, Now, Now.AddDays(90), existing).Value;

    [Fact] public void Usable_inside_validity_with_scope() => Assert.True(Issue().IsUsableAt(Now.AddDays(1), ApiKeyScope.Publish));

    [Fact] public void Not_usable_without_scope() => Assert.False(Issue().IsUsableAt(Now.AddDays(1), ApiKeyScope.Admin));

    [Fact]
    public void Revoked_key_is_not_usable()
    {
        var key = Issue();
        key.Revoke(Now);
        Assert.False(key.IsUsableAt(Now.AddDays(1), ApiKeyScope.Connect));
    }

    [Fact]
    public void At_most_two_valid_keys_per_node() =>
        Assert.True(ApiKey.Issue(new ApiKeyId("ak_3"), new NodeId("home"), new byte[32], ApiKeyScope.Connect, Now, Now.AddDays(1), 2).IsFailure);
}
