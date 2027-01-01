namespace MelodiasMario.Playback.Core.BotCommands;

/// <summary>Reads committed guild events and stream revisions from one consistent snapshot.</summary>
public interface IPlaybackEventReader
{
    /// <summary>A missing cursor requests only the current head.</summary>
    Task<PlaybackEventBatch> ReadAsync(ulong guildId, long? after, CancellationToken cancellationToken);
}
