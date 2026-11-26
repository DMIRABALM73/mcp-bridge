# End-to-end tests (Playwright)

Browser-level tests for the apps that actually serve a page: the local connector's minimal
management UI (spec 006, `FR-006-10`), on both stacks. Every other host (`Bridge.Host`,
`Client.Host`, `Cli`, and the Node `bridge`/`emcpc`/`lc-llm-engine` packages) is gRPC, WebSocket or
CLI only and has no browser surface, so it has no folder here. One folder per app.

| Folder | App | Status |
|---|---|---|
| `connector-host/` | `McpBridge.Connector.Host` (C#), `http://127.0.0.1:8765` | M1 status page implemented; tests run for real |
| `node-lmcpc/` | `@mcpbridge/lmcpc` (Node), same UI contract | Not implemented yet (`T006-011`, M4); tests are `test.fixme` |

## Run

```bash
cd tests/e2e
pnpm install
pnpm exec playwright install --with-deps chromium   # once, downloads the browser
pnpm test:connector-host
pnpm test:node-lmcpc   # currently all fixme until T006-011 lands
```

`connector-host/playwright.config.ts` starts the ASP.NET Core app itself (`dotnet run`, loopback
`8765`) and waits for it. `node-lmcpc` has no `webServer` wired yet, because the binary it would
start (`src/node/packages/lmcpc/src/host/main.ts`) currently just logs "not implemented yet" and
exits(1) — wiring a `webServer` against that would fail the whole run instead of one test.
Add it back the same way `connector-host` does once `T006-011` ships the Fastify UI.

Both UIs are loopback-only by design (`FR-006-01`); never change `baseURL` to a non-loopback
address.
