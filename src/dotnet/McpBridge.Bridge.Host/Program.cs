using McpBridge.Application;
using McpBridge.Bridge.Host.Features.Channel;
using McpBridge.Bridge.Host.Features.Listener;
using McpBridge.Infrastructure;

// EMCPB: the bridge role (mode A relay, or mode C next to an LMCPC). Stateless router (spec 003).
var builder = WebApplication.CreateBuilder(args);

// TODO(IP6-01): appsettings.json listens on https://0.0.0.0:7443, which is IPv4 only. https://[::]:7443 serves IPv4 and IPv6.
builder.WebHost.ConfigureKestrel(BridgeListener.Configure);

// TODO(B-5): bind and validate the McpBridge settings section.
// TODO(C-20): use the options pattern with ValidateOnStart.
builder.Services.AddGrpc(o =>
{
    o.MaxReceiveMessageSize = 1 << 20; // max_frame_bytes default; checked before parsing
    o.EnableDetailedErrors = builder.Environment.IsDevelopment();
});

builder.Services.AddMcpBridgeApplication();
builder.Services.AddMcpBridgeInfrastructure();

var app = builder.Build();
app.MapGrpcService<BridgeChannelGrpcService>();
// TODO(C-21): use TypedResults and a response record.
app.MapGet("/healthz", () => Results.Ok(new { role = "emcpb", status = "ok" }));
app.Run();
