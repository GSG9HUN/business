namespace MelodiasMario.Playback.Host.Owner;

public interface IPlaybackGuildInitializer
{
    Task EnsureGuildExistsAsync(ulong guildId, CancellationToken cancellationToken);
}
