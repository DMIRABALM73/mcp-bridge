using McpBridge.SharedKernel.Identity;
using McpBridge.SharedKernel.Primitives;
using McpBridge.SharedKernel.Results;

// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Domain.Trust.ApiKeys;

public readonly record struct ApiKeyId(string Value)
{
    public override string ToString() => Value;
}

[Flags]
public enum ApiKeyScope { None = 0, Connect = 1, Publish = 2, Subscribe = 4, Admin = 8 }

public sealed record ApiKeyIssued(ApiKeyId Id, NodeId Owner, ApiKeyScope Scopes, DateTimeOffset ValidUntil, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record ApiKeyRevoked(ApiKeyId Id, NodeId Owner, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Asymmetric API key (Ed25519). Only the public key is ever stored (spec 001, FR-001-09..11).</summary>
public sealed class ApiKey : AggregateRoot<ApiKeyId>
{
    public const int MaxValidKeysPerNode = 2;

    private ApiKey(ApiKeyId id, NodeId owner, byte[] publicKey, ApiKeyScope scopes, DateTimeOffset validFrom, DateTimeOffset validUntil)
        : base(id)
    {
        Owner = owner;
        PublicKey = publicKey;
        Scopes = scopes;
        ValidFrom = validFrom;
        ValidUntil = validUntil;
    }

    public NodeId Owner { get; }

    // TODO(C-4): expose ReadOnlyMemory<byte> (CA1819).
    public byte[] PublicKey { get; }

    public ApiKeyScope Scopes { get; }

    public DateTimeOffset ValidFrom { get; }

    public DateTimeOffset ValidUntil { get; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public static Result<ApiKey> Issue(ApiKeyId id, NodeId owner, ReadOnlySpan<byte> ed25519PublicKey, ApiKeyScope scopes,
        DateTimeOffset validFrom, DateTimeOffset validUntil, int currentlyValidForOwner)
    {
        if (ed25519PublicKey.Length != 32)
        {
            return ErrorInfo.Validation("apikey.public_key", "An Ed25519 public key is 32 bytes.");
        }

        if (validUntil <= validFrom)
        {
            return ErrorInfo.Validation("apikey.validity", "ValidUntil must be after ValidFrom.");
        }

        if (scopes == ApiKeyScope.None)
        {
            return ErrorInfo.Validation("apikey.scopes", "At least one scope is required.");
        }

        if (currentlyValidForOwner >= MaxValidKeysPerNode)
        {
            return ErrorInfo.Validation("apikey.too_many", "A node may hold at most two valid keys; revoke one first.");
        }

        var key = new ApiKey(id, owner, ed25519PublicKey.ToArray(), scopes, validFrom, validUntil);
        key.Raise(new ApiKeyIssued(id, owner, scopes, validUntil, validFrom));
        return key;
    }

    // TODO(SEC-04): scope None passes, because HasFlag(None) is always true. Require a real scope.
    public bool IsUsableAt(DateTimeOffset now, ApiKeyScope scope) =>
        RevokedAt is null && now >= ValidFrom && now < ValidUntil && Scopes.HasFlag(scope);

    public void Revoke(DateTimeOffset now)
    {
        if (RevokedAt is not null)
        {
            return;
        }

        RevokedAt = now;
        Raise(new ApiKeyRevoked(Id, Owner, now));
    }
}
