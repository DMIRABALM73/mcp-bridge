# Architecture overview

The bridge carries MCP JSON-RPC between an External Client (EC) and local MCP servers or LLM engines behind NAT. Normative detail is in [the protocol](../protocol/mcpbridge-protocol-v0.3.md); this page is the map.

## Topology (mode A, relay)

```mermaid
flowchart LR
  subgraph Internet["Internet side"]
    EC["EC<br/>app or agent"] -->|MCP JSON-RPC| EMCPC["EMCPC<br/>client module"]
  end
  subgraph Relay["Public host"]
    EMCPB["EMCPB<br/>bridge role<br/>stateless router"]
  end
  subgraph Home["Private network (NAT, dynamic IP)"]
    LMCPC["LMCPC<br/>local connector"] -->|LCP gRPC<br/>Unix socket / pipe| LC["LC<br/>MCP proxy or engine adapter"]
    LC -->|"HTTP(S), loopback or private network"| ENG["LLM engine<br/>native or OpenAI-compatible API"]
  end
  EMCPC <-->|EMCH: Noise hop + sealed E2E| EMCPB
  LMCPC -->|dials out<br/>EMCH| EMCPB
```

## Deployment modes

```mermaid
flowchart TB
  subgraph A["Mode A: relay on a third host"]
    a1[EMCPC] --> a2[(EMCPB)] 
    a3[LMCPC] --> a2
  end
  subgraph B["Mode B: bridge on the external side"]
    b1["EMCPC + EMCPB<br/>same process, worker thread"]
    b3[LMCPC] -->|WebSocket| b1
  end
  subgraph C["Mode C: bridge on the local side"]
    c1[EMCPC] --> c2["EMCPB + LMCPC"]
  end
```

| Mode | Listener | Fits | Binding |
|---|---|---|---|
| A | Public host with static DNS | Both ends on dynamic IPs | gRPC (HTTP/2) |
| B | External host accepts inbound HTTPS | Node-only shared or managed hosting | WebSocket |
| C | Reachable local address | On-site servers, classic OpenVPN shape | gRPC |

## Session sequence (three phases)

```mermaid
sequenceDiagram
  autonumber
  participant LC
  participant LMCPC
  participant EMCPB
  participant EMCPC
  participant EC
  Note over LMCPC,EMCPB: Phase 1: register
  LMCPC->>EMCPB: Control: Noise XX msg 1 to 3, both directions (empty payloads)
  EMCPB-->>LMCPC: sealed IdentityPayload (hop, responder first)
  LMCPC->>EMCPB: sealed IdentityPayload (hop)
  EMCPB-->>LMCPC: HandshakeResult
  LMCPC->>EMCPB: WhitelistRequest
  EMCPB-->>LMCPC: WhitelistResult (ACTIVE or PENDING_APPROVAL)
  LMCPC->>EMCPB: Register(endpoints)
  Note over EMCPC,EMCPB: Phase 2: authenticate and open
  EMCPC->>EMCPB: Control: Noise XX, then both IdentityPayloads
  EMCPC->>EMCPB: WhitelistRequest
  EMCPC->>EMCPB: ListEndpoints / OpenSession(alias)
  EMCPB-->>EMCPC: SessionReady(session_alias)
  EMCPB-->>LMCPC: SessionReady(session_alias)
  EMCPC->>LMCPC: Session call: E2E Noise XX, then both IdentityPayloads (forwarded by EMCPB)
  LMCPC-->>EMCPC: SessionAccepted (sealed)
  Note over LC,EC: Phase 3: LEMs
  LC->>LMCPC: LCP Subscribe(LcpHello)
  EC->>EMCPC: MCP request
  EMCPC->>LMCPC: sealed LemChunk(s)
  LMCPC->>LC: LcpEvent
  LC-->>LMCPC: LcpEvent (response / STREAM_DELTA)
  LMCPC-->>EMCPC: sealed LemChunk(s)
  EMCPC-->>EC: MCP result (CRC checked)
```

## Connection state machine

```mermaid
stateDiagram-v2
  [*] --> Connecting
  Connecting --> Handshaking: transport up
  Handshaking --> TrustPending: WARN certificate
  TrustPending --> Handshaking: operator accepts
  TrustPending --> Closed: rejected / 60 s
  Handshaking --> IpPending: first-seen prefix
  IpPending --> Active: approved
  IpPending --> Closed: denied / 60 s
  Handshaking --> Active: all factors pass
  Active --> Reconnecting: heartbeat lost / IP change
  Reconnecting --> Handshaking: redial with back-off
  Handshaking --> Closed: UNAUTHENTICATED / CERT_INVALID
  Closed --> [*]
```
[ASSUMPTION] State names redrawn from the doc's diagram; the doc's "Node states" section is normative.

## Where the code lives

See [context-map.md](context-map.md) for bounded contexts and [layering.md](layering.md) for the folder rules.
