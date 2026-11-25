namespace McpBridge.Domain.Channel.Connections;

/// <summary>Connection states (protocol: Node states). Sessions open only in Active.</summary>
public enum NodeState { Connecting, Handshaking, TrustPending, IpPending, Active, Reconnecting, Closed }
