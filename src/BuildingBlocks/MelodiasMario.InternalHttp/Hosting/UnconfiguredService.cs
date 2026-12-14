using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MelodiasMario.InternalHttp.Hosting;

/// <summary>Allow image health probes without exposing business operations or claiming readiness.</summary>
public static class UnconfiguredService
{
    public static void AddUnconfiguredHealthCheck(this IServiceCollection services)
    {
        services.AddHealthChecks().AddCheck(
            "configuration",
            () => HealthCheckResult.Unhealthy("Service configuration is disabled."),
            tags: ["ready"]);
    }
}
