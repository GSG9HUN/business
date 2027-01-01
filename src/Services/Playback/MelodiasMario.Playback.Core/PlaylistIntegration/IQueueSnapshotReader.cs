namespace MelodiasMario.Playback.Core.PlaylistIntegration;

/// <summary>Reads selected occurrences within one guild, including history.</summary>
public interface IQueueSnapshotReader
{
    Task<IReadOnlyList<QueueOccurrence>> ReadAsync(
        ulong guildId, IReadOnlyCollection<long> ids, CancellationToken cancellationToken);
}

public sealed record QueueOccurrence(
    ulong GuildId, long Id, string Identifier, string? Url, int Duration, string? ArtworkUri);
