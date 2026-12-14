using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Persistence.Queue.Entities;

namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>
/// Maps queue entities to immutable contracts while preserving source, batch, and playback-operation metadata.
/// </summary>
public static class QueueItemMapper
{

    /// <summary>
    /// Maps a tracked queue entity into its immutable queue contract including batch, source, and operation identity.
    /// </summary>
    /// <param name = "entity">The entity value used by this storage contract.</param>
    /// <returns>The mapped, normalized, or configured value described above.</returns>
    public static QueueItemRecord ToRecord(GuildQueueItemEntity entity)
    {
        return new QueueItemRecord(
            entity.Id,
            entity.GuildId,
            entity.Position,
            entity.TrackIdentifier,
            entity.SourceQuery,
            entity.SourceSearchMode,
            entity.RequestedBy,
            entity.State,
            entity.BatchId,
            entity.BatchItemId,
            entity.AddedAtUtc,
            entity.PlayedAtUtc,
            entity.SkippedAtUtc)
        {
            RequestedByDisplayName = entity.RequestedByDisplayName,
            EnqueueGroupId = entity.EnqueueGroupId,
            BatchPosition = entity.BatchPosition,
            PlaybackOperationId = entity.PlaybackOperationId
        };
    }
}
