using McpBridge.Application.Trust.IpApprovals.ListPending;
using Microsoft.Extensions.DependencyInjection;

namespace McpBridge.Application;

// TODO(L-2): rename to ApplicationServiceCollectionExtensions; the name clashes with a framework namespace.
public static class DependencyInjection
{
    /// <summary>Registers application handlers. Hosts call this; Infrastructure registers the ports.</summary>
    public static IServiceCollection AddMcpBridgeApplication(this IServiceCollection services)
    {
        // TODO(B-2): ApprovePrefixHandler is not registered and its TimeSpan cannot be resolved.
        services.AddScoped<ListPendingHandler>();
        return services;
    }
}
