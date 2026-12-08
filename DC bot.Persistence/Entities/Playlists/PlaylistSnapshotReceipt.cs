namespace DC_bot.Entities.Playlists;

/// <summary>Retained independently of playlist deletion so late retries cannot recreate deleted data.</summary>
public sealed class PlaylistSnapshotReceipt
{
    public ulong GuildId { get; set; }
    public ulong UserId { get; set; }
    public required string RequestId { get; set; }
    public required string Fingerprint { get; set; }
    public long PlaylistId { get; set; }
}
