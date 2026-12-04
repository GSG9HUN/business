using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MelodiasMario.Playlists.Api;

internal static class DependencyInjection
{
    internal static IServiceCollection AddMigrationFoundation(this IServiceCollection services)
    {
        // The skeleton must not report readiness before its dependencies have been migrated.
        services.AddHealthChecks()
            .AddCheck(
                "migration-not-activated",
                () => HealthCheckResult.Unhealthy("Service migration is not activated."),
                tags: new[] { "ready" });

        return services;
    }
}
