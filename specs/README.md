# Feature specs

Each folder follows the spec-kit layout (`spec.md`, `plan.md`, `tasks.md`, optional `data-model.md`, `contracts/`, `checklists/`). Normative protocol: [docs/protocol](../docs/protocol/mcpbridge-protocol-v0.3.md).

| Feature | Milestone | Contexts | Status |
|---|---|---|---|
| [001 Trust handshake: Noise XX, certificates and API keys](001-trust-handshake/spec.md) | M1 (C#), M2 (Node) | Trust, Channel | Draft |
| [002 IP whitelist with operator approval](002-ip-approval/spec.md) | M1 | Trust, Operations | Draft |
| [003 Transport and framing: gRPC, WebSocket, CRC, chunks, limits](003-transport-framing/spec.md) | M1 (gRPC), M3 (WebSocket) | Channel, Messaging | Draft |
| [004 End-to-end sessions: sealing, rekey and resume](004-e2e-sessions/spec.md) | M1 | Channel, Messaging | Draft |
| [005 MCP binding and Local Client Event Poll](005-mcp-binding/spec.md) | M1 (stdio, proxy), M2 (Node in-process) | Messaging, Endpoints, Channel | Draft |
| [006 Operator plane and management surfaces](006-operator-plane/spec.md) | M1 (CLI), M4 (web UI, MFA) | Operations, Trust | Draft |
| [007 Logging and storage](007-logging-storage/spec.md) | M1 | Operations | Draft |
| [008 LLM engine adapter, availability and cloud fallback](008-llm-engine-adapter/spec.md) | M1 (C# adapter), M2 (Node adapter, fallback) | Endpoints, Messaging | Draft |
| [009 Deployment: shared-host site with in-process bridge (mode B)](009-deployment-shared-host/spec.md) | M3 (after spike) | Channel, Operations (hosting) | Draft |
| [010 OpenAI-compatible engine plugins (desktop LLM clients)](010-engine-adapter-openai-compatible/spec.md) | M2 (parity adapter) | Endpoints, Messaging | Draft |
| [011 C# modernization to .NET 10 and C# 14 standards](011-csharp-standards/spec.md) | M1 (before the handshake wrapper) | all | In progress: phase 1 done |
| [012 .NET 11 and .NET 10 LTS targets with C# 14](012-dotnet-11-targets/spec.md) | M1 | all (build) | Planned: tasks not started |

## Milestones

| Milestone | Scope | Features |
|---|---|---|
| M1 | Mode A only; C# bridge, LMCPC, EMCPC; gRPC; Noise; LLM engine adapter; SQLite and logs; CLI approvals | 001, 002, 003 (gRPC), 004, 005 (stdio, proxy), 006 (CLI), 007, 008 (C# adapter) |
| M2 | Node parity; shared vectors; C# <-> Node interop matrix | 001-008 Node parts, 006 BridgeAdmin, 008 fallback and jobs, 010 (OpenAI-compatible adapter) |
| M3 | WebSocket binding and mode B, if the spike passes | 003 (WebSocket), 009 |
| M4 | Mode C, admin web UI with MFA, fuzzing, chaos tests, external crypto review | 006 (UI, MFA), hardening tasks everywhere |
