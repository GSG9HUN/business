using DC_bot.Interface.Service.Music.Queue;
using DC_bot.Interface.Service.Music.Queue.Models;
using DC_bot.Interface.Service.Music.Tracks;
using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Queue.UseCases;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DC_bot.Service.Music.Queue;

/// <summary>
/// Restores durable queue entries and applies queue edits and canonical batch-repeat operations.
/// </summary>
/// <param name="queueRepository">The queue repository dependency used by this boundary.</param>
/// <param name="addToQueueUseCase">Appends or inserts the encoded batch.</param>
/// <param name="clearQueueUseCase">Clears the waiting queue.</param>
/// <param name="moveQueueItemUseCase">Moves an occurrence against the observed order.</param>
/// <param name="removeQueueItemUseCase">Removes a numbered occurrence.</param>
/// <param name="shuffleQueueUseCase">Shuffles occurrences by identity.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="trackSerializer">The track serializer dependency used by this boundary.</param>
/// <param name="getQueueUseCase">Shared queue restoration and conditional repair.</param>
public class MusicQueueService(
    GetQueueUseCase<ILavaLinkTrack> getQueueUseCase,
    IQueueRepository queueRepository,
    ITrackSerializer trackSerializer,
    AddToQueueUseCase addToQueueUseCase,
    ClearQueueUseCase clearQueueUseCase,
    MoveQueueItemUseCase moveQueueItemUseCase,
    RemoveQueueItemUseCase removeQueueItemUseCase,
    ShuffleQueueUseCase<ILavaLinkTrack> shuffleQueueUseCase,
    ILogger<MusicQueueService>? logger = null) : IMusicQueueService
{
    private readonly ILogger<MusicQueueService> _logger = logger ?? NullLogger<MusicQueueService>.Instance;
    private readonly ITrackSerializer _trackSerializer = trackSerializer ?? throw new ArgumentNullException(nameof(trackSerializer));

    /// <summary>
    /// Atomically enables repetition of the live canonical batch when it contains active playback work.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task yielding whether the requested check or operation succeeded.</returns>
    public Task<bool> TryEnableBatchRepeatAsync(ulong guildId, CancellationToken cancellationToken = default) => queueRepository.TryEnableBatchRepeatAsync(guildId, cancellationToken: cancellationToken);

    /// <summary>
    /// Reports whether the guild has durable waiting queue entries.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task yielding whether the requested check or operation succeeded.</returns>
    public async Task<bool> HasTracks(ulong guildId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tracks = await queueRepository.AnyQueuedItemsAsync(guildId, cancellationToken: cancellationToken);
        _logger.LogDebug("Queue state queried for guild {GuildId}. Queued track count: {TrackCount}", guildId, tracks);
        return tracks;
    }

    /// <summary>
    /// Serializes incoming tracks and appends their source metadata to the active batch and waiting queue.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="tracks">The tracks supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public Task EnqueueMany(
        ulong guildId,
        IReadOnlyCollection<QueueTrackToEnqueue> tracks,
        CancellationToken cancellationToken = default)
    {
        return AddTracksAsync(guildId, tracks, false, cancellationToken);
    }

    /// <inheritdoc />
    public Task EnqueueNextAsync(ulong guildId, IReadOnlyCollection<QueueTrackToEnqueue> tracks, CancellationToken cancellationToken = default) =>
        AddTracksAsync(guildId, tracks, true, cancellationToken);

    private Task AddTracksAsync(ulong guildId, IReadOnlyCollection<QueueTrackToEnqueue> tracks, bool playNext, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(tracks);

        var queueItems = tracks.Select(track => new QueueItemToEnqueue(
                _trackSerializer.Serialize(track.Track),
                track.SourceQuery,
                SerializeSearchMode(track.SourceSearchMode),
                track.RequestedBy,
                track.RequestedByDisplayName))
            .ToArray();
        return addToQueueUseCase.ExecuteAsync(guildId, queueItems, playNext, cancellationToken);
    }

    /// <summary>
    /// Restores waiting tracks and conditionally skips corrupt queued occurrences.
    /// </summary>
    public async Task<IReadOnlyCollection<ILavaLinkTrack>> ViewQueue(ulong guildId, CancellationToken cancellationToken = default) =>
        (await getQueueUseCase.ExecuteAsync(guildId, false, cancellationToken)).Waiting;

    /// <inheritdoc />
    public async Task<Queue<ILavaLinkTrack>> GetQueue(ulong guildId, CancellationToken cancellationToken = default) =>
        new(await ViewQueue(guildId, cancellationToken));

    /// <summary>
    /// Restores all canonical items of the active batch, including played tracks, logging unparseable entries.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<IReadOnlyCollection<ILavaLinkTrack>> GetRepeatableQueue(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var batchItems = await queueRepository.GetActiveBatchItemsAsync(guildId, cancellationToken: cancellationToken);
        var repeatableQueue = new List<ILavaLinkTrack>(batchItems.Count);

        foreach (var item in batchItems)
        {
            try
            {
                repeatableQueue.Add(_trackSerializer.Deserialize(item.TrackIdentifier));
            }
            catch (OperationCanceledException)when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Skipping unparsable repeat-list track identifier for guild {GuildId}. Identifier: {Identifier}", guildId, item.TrackIdentifier);
            }
        }

        _logger.LogDebug("Repeatable queue snapshot loaded for guild {GuildId}. Track count: {TrackCount}", guildId, repeatableQueue.Count);
        return repeatableQueue;
    }

    /// <inheritdoc />
    public Task<int> ClearQueueWithCountAsync(ulong guildId, CancellationToken cancellationToken = default) =>
        clearQueueUseCase.ExecuteAsync(guildId, cancellationToken);

    /// <inheritdoc />
    public Task ClearQueue(ulong guildId, CancellationToken cancellationToken = default) =>
        clearQueueUseCase.ExecuteAsync(guildId, cancellationToken);

    /// <inheritdoc />
    public Task<QueueShuffleResult> ShuffleQueue(ulong guildId, CancellationToken cancellationToken = default) =>
        shuffleQueueUseCase.ExecuteAsync(guildId, cancellationToken);

    /// <inheritdoc />
    public Task<QueueMoveResult> MoveToIndex(ulong guildId, int trackIndex, int targetIndex, CancellationToken cancellationToken = default) =>
        moveQueueItemUseCase.ExecuteAsync(guildId, trackIndex, targetIndex, cancellationToken);

    /// <inheritdoc />
    public Task<QueueRemoveResult> RemoveAt(ulong guildId, int trackNumber, CancellationToken cancellationToken = default) =>
        removeQueueItemUseCase.ExecuteAsync(guildId, trackNumber, ReadRemovedTitle, cancellationToken);

    private string? ReadRemovedTitle(QueueItemRecord item)
    {
        try
        {
            return _trackSerializer.Deserialize(item.TrackIdentifier, item.Id).Title;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "Cannot read removed queue item {QueueItemId} for guild {GuildId}.", item.Id, item.GuildId);
            return null;
        }
    }

    /// <summary>
    /// Converts the selected provider to its persisted source-search-mode representation.
    /// </summary>
    /// <param name="sourceSearchMode">The source search mode supplied for this operation.</param>
    /// <returns>The formatted, serialized, or resolved text value.</returns>
    private static string? SerializeSearchMode(TrackSearchMode? sourceSearchMode)
    {
        if (sourceSearchMode is null)
        {
            return null;
        }

        var mode = sourceSearchMode.Value;

        if (mode == TrackSearchMode.YouTube)
        {
            return nameof(TrackSearchMode.YouTube);
        }

        if (mode == TrackSearchMode.YouTubeMusic)
        {
            return nameof(TrackSearchMode.YouTubeMusic);
        }

        if (mode == TrackSearchMode.SoundCloud)
        {
            return nameof(TrackSearchMode.SoundCloud);
        }

        if (mode == TrackSearchMode.Spotify)
        {
            return nameof(TrackSearchMode.Spotify);
        }

        if (mode == TrackSearchMode.AppleMusic)
        {
            return nameof(TrackSearchMode.AppleMusic);
        }

        if (mode == TrackSearchMode.Deezer)
        {
            return nameof(TrackSearchMode.Deezer);
        }

        if (mode == TrackSearchMode.YandexMusic)
        {
            return nameof(TrackSearchMode.YandexMusic);
        }

        if (mode == TrackSearchMode.Bandcamp)
        {
            return nameof(TrackSearchMode.Bandcamp);
        }

        if (mode == TrackSearchMode.None)
        {
            return nameof(TrackSearchMode.None);
        }

        return null;
    }
}
