namespace MelodiasMario.Discovery.Persistence.Database;

/// <summary>Read-only pg_catalog.pg_auth_members metadata used by the runtime readiness check.</summary>
internal sealed class RoleMembership
{
    /// <summary>Role that inherits privileges from a parent role.</summary>
    public uint Member { get; set; }
}
