namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Return a committed receipt or permanently close an interrupted command against late delivery.</summary>
public interface IPlaylistCommandSettlement
{
    Task<bool> SettleAsync(ulong guildId, string commandId, string type, CancellationToken cancellationToken);
}
