using McpBridge.Application.Trust.Ports;
using McpBridge.Infrastructure.Trust.IpApprovals;
using McpBridge.SharedKernel.Time;
using Microsoft.Extensions.DependencyInjection;

namespace McpBridge.Infrastructure;

// TODO(L-2): rename to InfrastructureServiceCollectionExtensions.
public static class DependencyInjection
{
    public static IServiceCollection AddMcpBridgeInfrastructure(this IServiceCollection services)
    {
        // TODO(C-2): register TimeProvider.System.
        // TODO(C-26): remove the task id from the comment below.
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IIpApprovalRepository, InMemoryIpApprovalRepository>(); // T002-009 replaces with SQLite
        return services;
    }
}
