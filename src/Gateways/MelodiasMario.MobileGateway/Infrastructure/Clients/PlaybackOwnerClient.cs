using MelodiasMario.MobileGateway.Core.Playback;
using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.Playback.Contracts.Owner.V1.Constants;

namespace MelodiasMario.MobileGateway.Services.Playback;

/// <summary>Validates Playback owner replies for guild-scoped reads and updates.</summary>
public sealed class PlaybackOwnerClient(PlaybackOwnerTransport transport) : ITrackDecoder
{
    private const string RepeatRoute = "repeat";
    private const string SelectionRoute = "read/selection";
    private const string TracksRoute = "read/tracks";

    public sealed record Effects(string Filters);

    public Task<Effects> EffectsAsync(ulong guildId, CancellationToken ct) =>
        transport.ReadAsync<Effects>($"read/effects/{guildId}", guildId, ct);

    /// <summary>Builds a mapper for the host projections that use decoded metadata.</summary>
    public async Task<TrackResponseMapper> DecodeAsync(ulong guildId, IEnumerable<string> identifiers, CancellationToken ct) =>
        new(await DecodeTracksAsync(guildId, identifiers, ct));

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, TrackMetadata?>> DecodeTracksAsync(
        ulong guildId,
        IEnumerable<string> identifiers,
        CancellationToken cancellationToken
    )
    {
        var tracks = new Dictionary<string, TrackMetadata?>(StringComparer.Ordinal);
        var batches = identifiers.Distinct(StringComparer.Ordinal)
            .Chunk(PlaybackReadLimits.MaximumBatchSize);

        foreach (var batch in batches)
        {
            var selection = new TrackSelection(guildId, batch);
            var decoded = await transport.ReadAsync<TrackMetadata?[]>(TracksRoute, guildId, cancellationToken, selection);

            if (batch.Length != decoded.Length)
            {
                throw new PlaybackUnavailableException(new InvalidDataException("Mismatched track count."));
            }

            for (var index = 0; index < batch.Length; index++)
            {
                tracks.Add(batch[index], decoded[index]);
            }
        }

        return tracks;
    }

    public async Task<PlaybackStateRecord> StateAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var state = await transport.ReadAsync<PlaybackStateRecord>($"read/state/{guildId}", guildId, cancellationToken);
        return state.GuildId == guildId ? state : throw new PlaybackUnavailableException(new InvalidDataException("Mismatched playback state."));
    }

    public Task<PresetPage> PresetsAsync(ulong guildId, int page, CancellationToken cancellationToken) =>
        transport.ReadAsync<PresetPage>($"read/presets/{guildId}?page={page}", guildId, cancellationToken);

    public Task<RepeatChangeResult> SetRepeatAsync(ulong guildId, ulong userId, string? mode, CancellationToken cancellationToken) =>
        transport.ReadAsync<RepeatChangeResult>(
            RepeatRoute,
            guildId,
            cancellationToken,
            new RepeatRequest(guildId, userId, mode),
            userId
        );

    public Task<GuildSettingsSnapshot> GetGuildSettingsAsync(ulong guildId, ulong userId, CancellationToken cancellationToken) =>
        transport.ReadAsync<GuildSettingsSnapshot>($"settings/{guildId}", guildId, cancellationToken, userId: userId);

    public async Task<GuildSettingsAccess> GetGuildSettingsAccessAsync(ulong guildId, ulong userId, CancellationToken cancellationToken) =>
        (await GetGuildSettingsAsync(guildId, userId, cancellationToken)).Access;

    public Task<IReadOnlyList<QueueItemRecord>> GetQueuedItemsAsync(ulong guildId, CancellationToken cancellationToken = default) =>
        QueueAsync($"read/queue/{guildId}", guildId, null, cancellationToken);

    public Task<IReadOnlyList<QueueItemRecord>> GetDisplayItemsAsync(ulong guildId, CancellationToken cancellationToken = default) =>
        QueueAsync($"read/display/{guildId}", guildId, null, cancellationToken);

    public async Task<IReadOnlyList<QueueItemRecord>> GetSnapshotItemsAsync(
        ulong guildId, IReadOnlyCollection<long> queueItemIds, CancellationToken cancellationToken)
    {
        var rows = new List<QueueItemRecord>();
        foreach (var ids in queueItemIds.Distinct().Chunk(PlaybackReadLimits.MaximumBatchSize))
        {
            var result = await QueueAsync(SelectionRoute, guildId, new QueueSelection(guildId, ids), cancellationToken);
            if (result.Any(row => !ids.Contains(row.Id)))
            {
                throw new PlaybackUnavailableException(new InvalidDataException("Mismatched queue selection."));
            }

            rows.AddRange(result);
        }

        return rows;
    }

    public async Task<IReadOnlyDictionary<ulong, GuildBotStatusRecord>> GetByGuildIdsAsync(
        IReadOnlyCollection<ulong> guildIds, CancellationToken ct = default)
    {
        var statuses = new Dictionary<ulong, GuildBotStatusRecord>();
        foreach (var ids in guildIds.Distinct().Chunk(PlaybackReadLimits.MaximumBatchSize))
        {
            var page = await transport.PresenceAsync<Dictionary<ulong, GuildBotStatusRecord>>(new PresenceSelection(ids), ct);
            foreach (var (id, value) in page)
            {
                if (!ids.Contains(id) || id != value.GuildId)
                {
                    throw new PlaybackUnavailableException(new InvalidDataException("Mismatched presence."));
                }

                statuses.Add(id, value);
            }
        }

        return statuses;
    }

    private async Task<IReadOnlyList<QueueItemRecord>> QueueAsync(string route, ulong guildId, QueueSelection? selection, CancellationToken ct)
    {
        var items = await transport.ReadAsync<QueueItemRecord[]>(route, guildId, ct, selection);
        return items.All(row => row.GuildId == guildId) ? items : throw new PlaybackUnavailableException(new InvalidDataException("Mismatched queue."));
    }
}
