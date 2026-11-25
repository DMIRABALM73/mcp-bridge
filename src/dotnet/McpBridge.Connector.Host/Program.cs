using McpBridge.Application;
using McpBridge.Connector.Host.Features.LocalUi;
using McpBridge.Infrastructure;

// LMCPC: local connector. Dials out to the bridge, serves LCP to local LCs, and (M4) the local management UI.
var builder = WebApplication.CreateBuilder(args);

// Local UI and admin are loopback only (spec 006, FR-006-01 and FR-006-10). Never bind to 0.0.0.0.
builder.WebHost.UseUrls("http://127.0.0.1:8765");

builder.Services.AddGrpc();
builder.Services.AddMcpBridgeApplication();
builder.Services.AddMcpBridgeInfrastructure();

var app = builder.Build();
app.MapLocalUi();
app.Run();
