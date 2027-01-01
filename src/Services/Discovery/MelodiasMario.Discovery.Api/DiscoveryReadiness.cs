using System.Data.Common;
using MelodiasMario.Discovery.Persistence.Database;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MelodiasMario.Discovery.Api;

/// <summary>Favorites and settings remain available when an optional provider is down.</summary>
internal sealed class DiscoveryReadiness(DiscoveryStoreStatus discoveryStoreStatus) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        try
        {
            return await discoveryStoreStatus.IsReadyAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Discovery transfer or runtime privileges are incomplete.");
        }
        catch (Exception exception) when (exception is DbException or TimeoutException)
        {
            return HealthCheckResult.Unhealthy("Discovery storage is unavailable.");
        }
    }
}
