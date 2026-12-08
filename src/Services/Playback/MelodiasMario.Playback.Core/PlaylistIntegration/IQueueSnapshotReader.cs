namespace MelodiasMario.Playback.Core.PlaylistIntegration;

/// <summary>Reads the selected occurrences in one guild-scoped query, including history.</summary>
public interface IQueueSnapshotReader
{
    Task<IReadOnlyList<QueueOccurrence>> ReadAsync(
        ulong guildId, IReadOnlyCollection<long> ids, CancellationToken cancellationToken);
}

public sealed record QueueOccurrence(
    ulong GuildId, long Id, string Identifier, string? Url, int Duration, string? ArtworkUri);
