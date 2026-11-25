using McpBridge.Application.Trust.IpApprovals.ListPending;
using Microsoft.Extensions.DependencyInjection;

namespace McpBridge.Application;

public static class DependencyInjection
{
    /// <summary>Registers application handlers. Hosts call this; Infrastructure registers the ports.</summary>
    public static IServiceCollection AddMcpBridgeApplication(this IServiceCollection services)
    {
        services.AddScoped<ListPendingHandler>();
        return services;
    }
}
