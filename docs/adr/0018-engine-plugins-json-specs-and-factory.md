# ADR 0018: Engine compatibility is a plugin: built-in drivers, JSON plugin specs, factory resolution

Status: Accepted · Date: 2026-11-26 · Source: David, 2026-11-26

## Decision

Engine connections are segmented by the client they are compatible with. The pieces are:

| Piece | What it is | Who changes it |
|---|---|---|
| **Plugin interface** | The one contract the adapter uses: build an engine request from a neutral tool call, and read the engine's reply into a neutral result | Developers |
| **Driver** | Built-in code for a family of wire formats: `openai-compatible` (server-sent events) and `json-lines` (one JSON object per line) | Developers |
| **Plugin spec** | One JSON file per compatible client: driver, supported operations and their paths, reply field mapping, tunable parameters | Operators |
| **Connection** | One engine instance: plugin spec id, engine URL, listed models, enabled tools, limits, tuned defaults | Operators |
| **Factory** | Resolves a connection to its plugin spec, then the spec to its driver, validates all three together, and returns the plugin | Developers |

- The MCP tool contract uses **neutral names** (`maxContextTokens`, `maxOutputTokens`, `inputTokens`, `outputTokens`, `text`). Each plugin spec maps them to its engine's field names.
- **Open parametrization:** a plugin spec MAY declare any further parameter, with its type, bounds, default and target field. Adding one needs no code. A caller can use only declared parameters.
- A plugin spec is **data, never code**. It selects a built-in driver by id; it cannot name an assembly, module, script or host. Its paths are relative, and it cannot write the request fields the driver owns (`model`, `messages`, `prompt`, `input`, `stream`).
- Validation fails closed: unknown fields, duplicate keys, unknown drivers and limits a plugin cannot enforce are errors, never ignored.

## Consequences

- A client that speaks an existing wire format is added with a JSON file only. A new wire format needs a new driver.
- Plugin specs live in `plugins/engines/` and are shared by both stacks; their schema is in `plugins/engines/schema/`.
- A plugin spec MAY be named for the client whose API it implements (Constitution XIV). Connections and test data select it by id; no code or requirement depends on the name.
- Plugin specs are operator-owned local configuration with the same trust as the connection config. A remote caller can neither choose nor change them.
- Spec 010 delivers the `openai-compatible` driver and per-client specs inside the one engine adapter, not a second adapter project.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
