---
applyTo: "proto/**,**/*.proto"
---

# Protobuf contract

- One package, `mcpbridge.v1`, in `proto/mcpbridge/v1/`. `option csharp_namespace = "McpBridge.Protocol.V1"` stays.
- Never renumber or reuse a field. Remove a field by adding it to `reserved`. New fields go in the reserved ranges already left in each message.
- Any wire change needs: a spec update in the owning `specs/NNN-*` folder, a new or updated vector in `testvectors/`, and regenerated code for both stacks in the same pull request.
- Run `buf lint` and `buf breaking --against '.git#branch=main'` before committing. Before MVP (Constitution XV) a breaking wire change is allowed when the spec or an ADR says why; the field rules above still apply. After MVP it also needs its bug report or feature improvement request.
