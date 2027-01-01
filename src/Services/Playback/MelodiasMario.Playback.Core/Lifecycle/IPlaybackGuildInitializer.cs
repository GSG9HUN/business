namespace MelodiasMario.Playback.Core.Lifecycle;

/// <summary>Bootstraps guild storage before Discord begins using the guild.</summary>
public interface IPlaybackGuildInitializer
{
    /// <summary>Creates a missing guild without changing an existing one.</summary>
    Task EnsureGuildExistsAsync(ulong guildId, CancellationToken cancellationToken);
}
