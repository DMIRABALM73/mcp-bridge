using McpBridge.Application.Trust.Ports;
using McpBridge.Infrastructure.Trust.IpApprovals;
using McpBridge.SharedKernel.Time;
using Microsoft.Extensions.DependencyInjection;

namespace McpBridge.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMcpBridgeInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IIpApprovalRepository, InMemoryIpApprovalRepository>(); // T002-009 replaces with SQLite
        return services;
    }
}
