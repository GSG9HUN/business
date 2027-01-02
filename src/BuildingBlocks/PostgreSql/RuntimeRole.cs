namespace MelodiasMario.PostgreSql;

/// <summary>Read-only projection of the current PostgreSQL role and its administrative capabilities.</summary>
internal sealed class RuntimeRole
{
    /// <summary>Catalog identifier used for role membership checks.</summary>
    public uint Id { get; set; }

    /// <summary>Effective role name.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Whether the role bypasses privilege checks.</summary>
    public bool Superuser { get; set; }

    /// <summary>Whether the role can create databases.</summary>
    public bool CreateDatabase { get; set; }

    /// <summary>Whether the role can create roles.</summary>
    public bool CreateRole { get; set; }

    /// <summary>Whether the role can initiate replication.</summary>
    public bool Replication { get; set; }

    /// <summary>Whether the role can bypass row security.</summary>
    public bool BypassRowSecurity { get; set; }
}
