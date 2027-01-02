namespace MelodiasMario.Discovery.Persistence.Database;

/// <summary>Read-only pg_catalog.pg_attribute metadata used by the runtime readiness check.</summary>
internal sealed class RelationColumn
{
    /// <summary>Relation identifier in the catalog.</summary>
    public uint TableId { get; set; }

    /// <summary>Positive for user-defined columns.</summary>
    public short Number { get; set; }

    /// <summary>Column name used for privilege checks.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Whether the column was removed from the relation.</summary>
    public bool Dropped { get; set; }
}
