namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Read-only public.playlist_schema_migrations metadata used by the runtime readiness check.</summary>
internal sealed class SchemaMigration
{
    /// <summary>Installed migration number.</summary>
    public int Version { get; set; }
}
