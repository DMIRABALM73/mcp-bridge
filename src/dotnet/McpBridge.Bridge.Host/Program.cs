using McpBridge.Application;
using McpBridge.Bridge.Host.Features.Channel;
using McpBridge.Infrastructure;
using Microsoft.AspNetCore.Server.Kestrel.Core;

// EMCPB: the bridge role (mode A relay, or mode C next to an LMCPC). Stateless router (spec 003).
var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.ConfigureEndpointDefaults(o => o.Protocols = HttpProtocols.Http2);
    // HTTP/2 abuse guards (Rapid Reset, CONTINUATION floods): cap concurrent streams per connection.
    kestrel.Limits.Http2.MaxStreamsPerConnection = 256;
    kestrel.Limits.MaxRequestBodySize = null;
});

builder.Services.AddGrpc(o =>
{
    o.MaxReceiveMessageSize = 1 << 20; // max_frame_bytes default; checked before parsing
    o.EnableDetailedErrors = builder.Environment.IsDevelopment();
});
builder.Services.AddMcpBridgeApplication();
builder.Services.AddMcpBridgeInfrastructure();

var app = builder.Build();
app.MapGrpcService<BridgeChannelGrpcService>();
app.MapGet("/healthz", () => Results.Ok(new { role = "emcpb", status = "ok" }));
app.Run();
