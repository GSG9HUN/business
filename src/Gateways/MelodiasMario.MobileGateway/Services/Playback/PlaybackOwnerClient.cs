using MelodiasMario.MobileGateway.Mapping;

namespace MelodiasMario.MobileGateway.Services.Playback;

public sealed class PlaybackOwnerClient(PlaybackOwnerTransport transport)
{
    public sealed record Effects(string? Filters);

    public Task<Effects> EffectsAsync(ulong guildId, CancellationToken ct) =>
        transport.ReadAsync<Effects>($"read/effects/{guildId}", guildId, ct);

    public async Task<TrackResponseMapper> DecodeAsync(ulong guildId, IEnumerable<string> identifiers, CancellationToken ct)
    {
        var tracks = new Dictionary<string, TrackMetadata?>(StringComparer.Ordinal);
        foreach (var batch in identifiers.Distinct(StringComparer.Ordinal).Chunk(1000))
        {
            var decoded = await transport.ReadAsync<TrackMetadata?[]>("read/tracks", guildId, ct, new TrackSelection(guildId, batch));
            if (batch.Length != decoded.Length)
            {
                throw new PlaybackUnavailableException(new InvalidDataException("Mismatched track count."));
            }
            for (var index = 0; index < batch.Length; index++)
            {
                tracks.Add(batch[index], decoded[index]);
            }
        }
        return new TrackResponseMapper(tracks);
    }

    public async Task<PlaybackStateRecord> StateAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var state = await transport.ReadAsync<PlaybackStateRecord>($"read/state/{guildId}", guildId, cancellationToken);
        return state.GuildId == guildId ? state : throw new PlaybackUnavailableException(new InvalidDataException("Mismatched playback state."));
    }

    public Task<PresetPage> PresetsAsync(ulong guildId, int page, CancellationToken cancellationToken) =>
        transport.ReadAsync<PresetPage>($"read/presets/{guildId}?page={page}", guildId, cancellationToken);

    public Task<RepeatChangeResult> SetRepeatAsync(ulong guildId, ulong userId, string? mode, CancellationToken cancellationToken) =>
        transport.ReadAsync<RepeatChangeResult>("repeat", guildId, cancellationToken, new RepeatRequest(guildId, userId, mode), userId);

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
        foreach (var ids in queueItemIds.Distinct().Chunk(1000))
        {
            var result = await QueueAsync("read/selection", guildId, new QueueSelection(guildId, ids), cancellationToken);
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
        foreach (var ids in guildIds.Distinct().Chunk(1000))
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
