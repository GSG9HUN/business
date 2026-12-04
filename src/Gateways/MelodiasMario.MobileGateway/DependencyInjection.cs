using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MelodiasMario.MobileGateway;

internal static class DependencyInjection
{
    internal static IServiceCollection AddMigrationFoundation(this IServiceCollection services)
    {
        // Deliberately fail readiness until the owning service has been wired and cut over.
        services.AddHealthChecks().AddCheck(
            "migration-not-activated",
            () => HealthCheckResult.Unhealthy("Service migration is not activated."),
            tags: new[] { "ready" });
        return services;
    }
}
