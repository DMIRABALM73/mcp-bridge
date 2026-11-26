# Reference deployment: shared-host site + home LLM engine

> Exported from the reference-case tab of the spec doc (rev 16), 2026-11-25. Acceptance scenario for M1-M3 and the shared-host spike. Implemented by `specs/008-llm-engine-adapter` and `specs/009-deployment-shared-host`.

## Reference example

The products named here are **examples of a class**. None is a target or a requirement (Constitution XIV). The rest of this document describes the class, and applies to any product that fits it.

| Class | What qualifies | Reference example |
|---|---|---|
| Shared or managed host | One application stack per plan (here Node.js), one HTTPS port | Hostinger managed Node.js hosting; GoDaddy shared hosting has the same kind of limit |
| LLM engine with a native HTTP API | Privately hosted, reachable only by the adapter | Ollama, used for worked examples and the first M1 tests. Its default address is `127.0.0.1:11434`, and CVE-2024-37032 (path traversal in model pulls; from memory, to verify) shows why engines must be kept current |
| Other engines | Native or OpenAI-compatible HTTP API, on Windows, macOS or Linux | Servers: Hugging Face TGI, vLLM. Desktop clients: LM Studio, GPT4All, Jan, llama.cpp/koboldcpp, text-generation-webui, LocalAI |

## Scenario

A Node.js 22 site on a shared host uses the client module to send prompts and MCP calls to a privately hosted LLM engine on a home machine behind a 200 Mb residential line, and uses the answers in its own prompts, MCP calls, workflows and processes.

## Recommended setup

**Use mode B with the bridge inside the site's own Node process: it accepts the home connector's WebSocket on the site's normal HTTPS port, and the home connector dials out to it.** The home machine needs no open port, no fixed IP and no third server. If the host fails the spike below, switch to mode A with a small VPS as relay; nothing else changes.

```mermaid
flowchart LR
  subgraph SharedHost["Shared host, managed Node.js 22"]
    SITE["Site app (EC)<br/>workflows, jobs"] -->|MCP Client + Transport| EMCPC["@mcpbridge/emcpc"]
    EMCPC --> BR["@mcpbridge/bridge<br/>worker_thread, holds keys<br/>wss://site/mcpbridge"]
  end
  subgraph Home["Home machine, residential ISP"]
    LM["@mcpbridge/lmcpc"] -->|LCP| LCO["@mcpbridge/lc-llm-engine"]
    LCO -->|HTTP on 127.0.0.1| ENG[LLM engine]
  end
  LM -->|dials out, WebSocket, 15 s heartbeat| BR
  SITE -.->|offline + fallback configured| CLOUD["Cloud OpenAI-compatible API"]
```

WebSocket rather than gRPC, because managed Node hosting normally sits behind an HTTP/1.1 proxy; on a VPS (mode A relay), gRPC works too — confirmed, see `specs/009-deployment-shared-host/spec.md` Clarifications.

## Components and configuration

Package names are proposals. **[ASSUMPTION]**

| Component | Runs on | Package | Job |
|---|---|---|---|
| Site app (EC) | Shared host, Node.js 22 | Your code | Builds prompts, calls tools, runs workflows; uses the standard MCP `Client` |
| Client module (EMCPC) | Inside the site process | `@mcpbridge/emcpc` | An MCP client transport: Noise keys, sessions, sealing, CRC |
| Bridge role (EMCPB) | Inside the site's Node process, in a worker thread | `@mcpbridge/bridge` | WebSocket listener at `wss://<site domain>/mcpbridge`; approvals and trust warnings in the site admin |
| Local connector (LMCPC) | Home machine | `@mcpbridge/lmcpc` (or the C# service) | Dials out to the site, reconnects after drops and IP changes |
| Engine adapter (LC) | Home machine, or any host that reaches the engine privately | `@mcpbridge/lc-llm-engine` | Exposes the engine as MCP tools through the plugin its connection selects; calls only that connection's engine URL |

### Site side (shared host)

```json
{
  "role": "emcpc+bridge",
  "deploymentId": "site-prod",
  "listen": { "binding": "websocket", "path": "/mcpbridge" },
  "trustProfile": "production",
  "keys": "/home/<user>/mcpbridge/keys",
  "storage": { "sqlite": "/home/<user>/mcpbridge/data/bridge.db", "encryptAtRest": true },
  "logs": { "dir": "/home/<user>/mcpbridge/logs", "maxFileBytes": 5242880, "roll": "daily" },
  "limits": { "maxSessions": 16, "maxChunkBytes": 65536, "maxMessageBytes": 16777216, "heartbeatIntervalMs": 15000 }
}
```

Keys, database and logs live outside `public_html`, readable only by the site's account.

### Home side

```json
{
  "role": "lmcpc",
  "deploymentId": "site-prod",
  "dial": "wss://<site domain>/mcpbridge",
  "endpoints": [
    { "id": "llm-main", "kind": "llm-engine", "allowedClients": ["site-prod-web"] }
  ],
  "lc": {
    "id": "llm-main",
    "plugin": "<plugin spec id from plugins/engines>",
    "engineUrl": "http://127.0.0.1:<engine port>",
    "models": ["<chat-model>", "<small-chat-model>", "<embedding-model>"],
    "tools": ["chat", "generate", "embed", "list_models"],
    "limits": { "maxConcurrent": 2, "maxQueue": 32, "maxRequestSeconds": 300, "maxContextTokens": 8192, "maxOutputTokens": 2048 }
  }
}
```

The `lc` block is one engine connection, kept in its own file. Model names are placeholders; only the listed models are callable, and only the four listed tools exist. Its plugin spec ([ADR 0018](../adr/0018-engine-plugins-json-specs-and-factory.md)) must support every enabled tool and limit: a client that cannot set the context size cannot take `maxContextTokens`. Optional `parameterDefaults` tune a connection.

## How one prompt travels

1. A workflow on the site calls `client.callTool({ name: "chat", arguments: { model, messages } })` on endpoint `llm-main`.
2. The client module seals the request and sends it to the bridge role, which forwards it unchanged over the connector's WebSocket.
3. The home connector unseals it, checks the CRC, and hands it to the engine adapter over the local socket.
4. The adapter calls the engine's chat API with streaming on and turns each token batch into an MCP progress notification.
5. Progress notifications flow back sealed; the site can show partial text. The final tool result carries the full answer, token counts and `request_crc32c`.
6. The site uses the answer in its next prompt, MCP call or workflow step.

```ts
import { Client } from "@modelcontextprotocol/sdk/client/index.js";
import { BridgeClientTransport } from "@mcpbridge/emcpc";

const transport = new BridgeClientTransport({
  config: "/home/<user>/mcpbridge/site.json",
  endpoint: "llm-main",
});
const client = new Client({ name: "site", version: "1.0.0" });
await client.connect(transport);

const result = await client.callTool(
  { name: "chat", arguments: { model: "<chat-model>", messages: [{ role: "user", content: prompt }] } },
  undefined,
  { timeout: 300_000, onprogress: (p) => publishPartial(jobId, p), signal: abort.signal },
);
```

Aborting `signal` sends `notifications/cancelled`; the adapter aborts the engine request and the GPU is freed.

### Do not hold a visitor's request open

A local model can take 10-120 s, and a cold model load adds more. Web requests through a shared host's proxy should not wait that long. **[ASSUMPTION]** Exact proxy timeout to confirm in the spike.

- The site stores each call as a job in its SQLite (`queued`, `running`, `done`, `failed`, `offline`) and returns a job id at once.
- First release (David, 2026-11-25): only server-side workflows use answers, and they simply `await` the job.
- Jobs survive a site restart: queued jobs are re-sent when the connector is back.

Live view in the browser comes later. Progress notifications are already carried and stored with the job, so adding Server-Sent Events needs no protocol change, only a host check that long-lived streams stay open.

## Capacity, availability and timeouts

The home GPU, not the 200 Mb line, sets the limit. A streamed answer at 50 tokens/s is about 1 KB/s with framing; 20 parallel answers use roughly 0.2 Mb/s of upload. 1 000 embedding vectors of 1 024 floats are about 4 MB.

### Concurrency

- An engine typically runs a limited number of requests per model at once and queues the rest.
- The adapter's `maxConcurrent` should equal the engine's parallel-request limit, and `maxQueue` should be small (32), so the site gets a fast `RATE_LIMITED` with `retry_after_ms` instead of a request that waits minutes.
- Per-user limits on the site protect the GPU from one visitor or one runaway workflow.

### When the home machine is away

| Event | What the site sees | Handling |
|---|---|---|
| PC asleep, engine stopped, power cut | `PEER_OFFLINE` or `ENDPOINT_UNKNOWN` | Job goes to `offline`; retried when the connector registers again, or failed after its TTL |
| Router reboot or ISP drop | Connection lost for seconds to minutes | Connector reconnects with back-off; sessions resume within `resume_window_seconds` (300 s) |
| New public IP | First connection from a new prefix | Held in approval pending unless the prefix is already approved |
| The host restarts or redeploys the app | All connections drop | Connector reconnects; the site re-sends queued jobs |
| Model not loaded yet | First answer slow (cold load) | Where the engine supports it, the adapter asks it to keep listed models loaded (for example 30 min) |

Offline rule (David, 2026-11-25): when the home connector is not available, the endpoint is marked offline at once and new jobs do not wait for it. If a cloud option is configured, the site switches those jobs over to it; when the connector registers again, new jobs go back to the home engine. ("switch-off" read as "switch over to the cloud option".)

```json
{
  "endpoint": "llm-main",
  "whenOffline": "markOffline",
  "fallback": {
    "enabled": true,
    "kind": "openai-compatible",
    "baseUrl": "https://<cloud provider>/v1",
    "apiKeyEnv": "CLOUD_LLM_KEY",
    "modelMap": { "<chat-model>": "<cloud model>" }
  }
}
```

- Each result records where it came from (`source: "local"` or `"cloud"`).
- A job or workflow marked `localOnly` never switches to the cloud; it fails as offline instead.
- The switch happens per job at dispatch; a running job is not moved. If the connection drops mid-answer, that job is retried once on the cloud option, unless it is `localOnly`.

### Timeouts to set

| Where | Value | Why |
|---|---|---|
| Heartbeat | 15 s | Keeps the home router's NAT entry and the host's WebSocket alive |
| MCP call timeout on the site | 300 s for chat, 60 s for embed | Long generations, with progress resetting the clock |
| Visitor HTTP request | A few seconds | Return a job id; never wait for the model |
| Resume window | 300 s | Covers router reboots without losing sessions |

## Security specifics

### The engine on the home machine

- The engine SHOULD stay bound to `127.0.0.1`. An engine elsewhere on a private network (edge, DMZ, bridge network or another station) MAY listen on its private address; by default the adapter reaches only loopback, RFC 1918 and IPv6 unique-local addresses, checked when it connects ([ADR 0017](../adr/0017-engine-addresses-loopback-or-private-network.md)). Any other address needs `"allowNonPrivateAddresses": true` on that one connection; leave it off unless the network requires it. Plain `http` works only on the local network unless the process environment is `development`, so a public engine needs `https`. Cloud-metadata addresses are always refused. Beyond loopback, plain `http` sends prompts and answers unencrypted. An engine bound to a network address accepts any host that can reach it, so firewall it to the adapter's host. Do not port-forward the engine or expose it to the internet.
- Keep the engine updated (see the CVE example under Reference example).
- The adapter exposes only `chat`, `generate`, `embed` and `list_models`, and only for listed models. The engine's management calls (for example pull, push, create, copy, delete) are never reachable.
- Caps on context size, output tokens and request time per call (OWASP LLM10).

### Model output on the site

Answers from the local model are untrusted text. Workflows MUST validate them before acting, and MUST NOT execute tool calls, code or URLs taken from model output without their own checks (OWASP LLM05, LLM01).

### Residential line: dynamic IP and CGNAT

- Many residential ISPs use carrier-grade NAT; the public IPv4 is shared and changes often. IPv6 is usually a stable /56 or /64.
- The IP whitelist is a second layer, not identity.
- The operator MAY approve a wider prefix for this one node id (an IPv6 /56, or an IPv4 /24 if CGNAT rotates within it). Wider prefixes never apply to other nodes.
- The 15 s heartbeat keeps NAT mappings open.

### Shared-host side

- Noise, certificate and API keys sit outside `public_html`, readable only by the site account; the hosting provider's staff with server access could still read them (accepted residual risk for mode B).
- Site node certificates last 7 days or less and renew automatically: the home side runs the private CA, and the site requests renewal over its authenticated control connection. **[ASSUMPTION]**
- SQLite is encrypted at rest (SQLCipher-compatible build), or, if no encrypted build loads, holds only metadata and no prompts.
- The site's own login decides which visitors and workflows may call the model, with per-user rate limits.

**Bridge inside the site process (David's choice).** The platform gives the app one port and the WebSocket upgrade arrives on it. A flaw in the site's code could reach the bridge's keys and session state. To limit that:

- The bridge and client module run in a Node `worker_thread`, so a slow page cannot stall heartbeats and the keys are loaded only in that worker.
- The site talks to the worker only through the MCP transport interface; it never reads key files or the bridge database directly.
- Site dependencies are kept minimal and audited (`pnpm audit` in CI).

## Shared-host spike

| Check | How | Pass when |
|---|---|---|
| WebSocket upgrade on the site domain | Node 22 `ws` server on `/mcpbridge`, client from the home machine | `wss://` connects through the host's proxy |
| Idle and lifetime limits | Hold the connection 24 h with 15 s heartbeats | No cuts, or reconnect in under 5 s when cut |
| In-process bridge | Bridge in a worker thread of the site process, under 16 sessions of load | Site pages stay responsive (event-loop delay under 50 ms) and the upgrade reaches the app on its normal port |
| Restart behaviour | Redeploy the site during the test | Connector is back within 30 s |
| Private writable directory | Keys, SQLite and logs outside `public_html` | Persists across deploys, not web-readable |
| Native modules | Load `better-sqlite3` and a CRC-32C package | Loads, or `node:sqlite` and pure-JS fallbacks work on Node 22 |
| Visitor request timeout | A test page that waits 30, 60, 120 s | Know the limit, to size the job pattern |
| Resource limits | Watch memory and process count under 16 sessions | Stays inside the plan's limits |

## Answered questions (David, 2026-11-25)

- [x] Hosting: shared or managed Node.js hosting, not a VPS (for the provider in this case, see Reference example).
- [x] Bridge placement: inside the site's own process.
- [x] Home offline: mark the endpoint offline; switch to the cloud option when one is configured.
- [x] Browser streaming: workflows only for now; live browser view later, no protocol change needed.
