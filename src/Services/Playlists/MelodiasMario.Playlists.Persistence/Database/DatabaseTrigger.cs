namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Read-only pg_catalog.pg_trigger metadata used by the runtime readiness check.</summary>
internal sealed class DatabaseTrigger
{
    /// <summary>Identifier of the relation that owns the trigger.</summary>
    public uint TableId { get; set; }

    /// <summary>Trigger name within this relation.</summary>
    public string Name { get; set; } = null!;

    /// <summary>PostgreSQL trigger firing mode.</summary>
    public char Mode { get; set; }
}
