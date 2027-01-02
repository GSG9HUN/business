namespace MelodiasMario.Discovery.Persistence.Database;

/// <summary>Read-only public.discovery_status metadata used by the runtime readiness check.</summary>
internal sealed class DiscoveryStatus
{
    /// <summary>Ordered migration versions exposed to the restricted runtime.</summary>
    public int[] InstalledVersions { get; set; } = [];
}
