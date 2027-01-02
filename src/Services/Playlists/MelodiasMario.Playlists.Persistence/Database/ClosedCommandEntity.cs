namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Maps the playlist_closed_commands columns used by this service.</summary>
internal sealed class ClosedCommandEntity
{
    /// <summary>Guild identifier stored in playlist_closed_commands.</summary>
    public ulong GuildId { get; set; }

    /// <summary>Command identifier stored in playlist_closed_commands.</summary>
    public string CommandId { get; set; } = null!;
}
