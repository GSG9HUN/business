namespace MelodiasMario.Identity.Core.Guilds;

/// <summary>Reads membership and premium state atomically without creating a missing guild.</summary>
public interface IPlaylistAccessReader
{
    /// <summary>Returns the stored premium flag, membership and expiration for an existing guild.</summary>
    Task<(bool Premium, bool Member, DateTimeOffset? Until)?> ReadPlaylistAccessAsync(
        ulong guildId,
        ulong userId,
        CancellationToken cancellationToken
    );
}
