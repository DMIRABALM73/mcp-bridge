using McpBridge.Application.Trust.IpApprovals.ListPending;

namespace McpBridge.Connector.Host.Features.LocalUi;

// TODO(L-11): move the page to wwwroot/.
// TODO(C-21): use TypedResults and a status record.
// TODO(C-26): remove the story and milestone notes.
/// <summary>Minimal local management UI (spec 006, US3). M1 exposes read-only status; screens arrive in M4.</summary>
public static class LocalUiEndpoints
{
    public static IEndpointRouteBuilder MapLocalUi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/status", () => Results.Ok(new { role = "lmcpc", state = "Connecting", endpoints = Array.Empty<object>() }));
        api.MapGet("/approvals", async (ListPendingHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(new ListPendingQuery(), ct)));
        app.MapGet("/", () => Results.Content(Page, "text/html"));
        return app;
    }

    private const string Page = """
        <!doctype html><html lang="en"><meta charset="utf-8"><title>MCP Bridge connector</title>
        <body style="font-family:system-ui;margin:2rem;max-width:48rem">
        <h1>MCP Bridge connector</h1>
        <p>Status, Approvals, Keys and certificates, Endpoints and models, Logs, Settings arrive in M4 (spec 006).</p>
        <pre id="s">loading…</pre>
        <script>fetch('/api/status').then(r=>r.json()).then(j=>document.getElementById('s').textContent=JSON.stringify(j,null,2))</script>
        </body></html>
        """;
}
