// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.SharedKernel.Identity;

/// <summary>Node identity as bound in the certificate SAN URI. [ASSUMPTION] Format mcpbridge://&lt;deployment&gt;/&lt;node&gt;.</summary>
public readonly record struct NodeId(string Value)
{
    public override string ToString() => Value;
}

// TODO(C-9): DeploymentId and NodeRole have no references.
public readonly record struct DeploymentId(string Value)
{
    public override string ToString() => Value;
}

public enum NodeRole { Emcpc, Emcpb, Lmcpc }
