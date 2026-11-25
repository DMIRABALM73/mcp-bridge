# Context map (DDD)

Five bounded contexts over a shared kernel. Each owns its language, aggregates and storage tables.

```mermaid
flowchart LR
  SK[[SharedKernel<br/>NodeId, DeploymentId, Result, ProtocolErrorCode, IClock]]
  T[Trust<br/>certificates, API keys,<br/>IP approvals, peer nodes]
  CH[Channel<br/>connections, sessions,<br/>routing, resume]
  M[Messaging<br/>LEM, chunking, CRC,<br/>compression, limits]
  E[Endpoints<br/>registry, availability,<br/>dispatch and fallback]
  O[Operations<br/>operators, roles, audit,<br/>logging, config]
  T -- "PeerAccepted / PeerRejected" --> CH
  CH -- "SessionOpened / SessionClosed" --> M
  E -- "EndpointRegistered / EndpointOffline" --> CH
  O -- "DecisionRecorded" --> T
  T -. "audit facts" .-> O
  CH -. "audit facts" .-> O
  SK --- T & CH & M & E & O
```

| Context | Owns (aggregates) | Ubiquitous language | Tables (SQLite) | Spec folders |
|---|---|---|---|---|
| Trust | `PeerNode`, `ApiKey`, `IpApproval`, `CertificatePin` | trust level, pin, scope, prefix, pending approval | `nodes`, `api_keys`, `ip_approvals` | 001, 002 |
| Channel | `NodeConnection`, `BridgedSession` | hop, session alias, channel name (EMCH-xxxxxxxx), resume, rekey | `sessions` | 003, 004 |
| Messaging | `LemMessage` (reassembly) | LEM kind, chunk, seq/ack, payload CRC, limits | none (in flight only) | 003, 005 |
| Endpoints | `Endpoint`, `DispatchPolicy` | endpoint alias, allowed clients, offline, fallback, local only | `endpoints` | 005, 008 |
| Operations | `Operator`, `AuditEntry` | operator, role, MFA, decision, log chain | `config`, `events`, `audit_chain` | 006, 007 |

## Relationships

- **Trust -> Channel (customer/supplier):** Channel asks Trust's application service `EvaluatePeer` during the hop and E2E handshakes; Trust never sees frames.
- **Endpoints -> Channel:** Channel routes `OpenSession` by endpoint alias using the Endpoints read model, and checks `allowed_clients`.
- **Operations <- everyone (published language):** contexts publish audit facts as domain events; Operations writes the log line and audit row. Operations decisions (approve, accept warning, revoke key) are commands into Trust.
- **Messaging** is a pure library context used by Channel on both endpoints; it has no persistence.
- **Protocol (anti-corruption layer):** generated Protobuf types live only in `McpBridge.Protocol` / `@mcpbridge/protocol`. Infrastructure maps them to domain types; Domain and Application never import them.
