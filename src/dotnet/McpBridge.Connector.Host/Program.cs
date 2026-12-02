using McpBridge.Application;
using McpBridge.Connector.Host.Features.LocalUi;
using McpBridge.Infrastructure;

// LMCPC: local connector. Dials out to the bridge, serves LCP to local LCs, and (M4) the local management UI.
var builder = WebApplication.CreateBuilder(args);

// Local UI and admin are loopback only (spec 006, FR-006-01 and FR-006-10). Never bind to 0.0.0.0.
// TODO(IP6-02): IPv4 loopback only. http://localhost:8765 serves both loopbacks; FR-006-10 names 127.0.0.1, so change the spec first.
// TODO(C-26): remove the milestone note at the top of this file.
builder.WebHost.UseUrls("http://127.0.0.1:8765");

// TODO(B-5): bind and validate the McpBridge settings section.
builder.Services.AddGrpc();
builder.Services.AddMcpBridgeApplication();
builder.Services.AddMcpBridgeInfrastructure();

var app = builder.Build();
app.MapLocalUi();
app.Run();
