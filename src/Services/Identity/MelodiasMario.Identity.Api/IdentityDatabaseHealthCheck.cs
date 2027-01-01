using MelodiasMario.Identity.Persistence.Database;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MelodiasMario.Identity.Api;

/// <summary>Reports the Identity storage probe through ASP.NET readiness checks.</summary>
internal sealed class IdentityDatabaseHealthCheck(IdentityStorageProbe identityStorageProbe) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return await identityStorageProbe.IsReadyAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Identity runtime role or schema is unavailable.");
    }
}
