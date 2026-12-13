using DC_bot.Interface.Service.Persistence.GuildBotStatus;
using DC_bot.Interface.Service.Persistence.Models.GuildBotStatus;
using DC_bot.Interface.Service.Persistence.Models.Playback;
using MelodiasMario.MobileGateway.Clients;
using MelodiasMario.Playback.Contracts.Owner.V1;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Views;

namespace API.Services.Playback;

/// <summary>Preserves the public REST and SignalR mappers while replacing their storage inputs.</summary>
public sealed class PlaybackOwnerClient(PlaybackOwnerTransport transport) :
    IPlaybackView, IQueueView, IGuildStatusReader, IGuildSettingsReader, IGuildSettingsAccess
{
    public async Task<PlaybackStateRecord> StateAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var state = await transport.ReadAsync<PlaybackStateRecord>($"read/state/{guildId}", guildId, cancellationToken);
        return state.GuildId == guildId ? state : throw new PlaybackUnavailableException(new InvalidDataException("Mismatched playback state."));
    }

    public Task<PresetPage> PresetsAsync(ulong guildId, int page, CancellationToken cancellationToken) =>
        transport.ReadAsync<PresetPage>($"read/presets/{guildId}?page={page}", guildId, cancellationToken);

    public Task<RepeatChangeResult> SetRepeatAsync(ulong guildId, ulong userId, string? mode, CancellationToken cancellationToken) =>
        transport.ReadAsync<RepeatChangeResult>("repeat", guildId, cancellationToken, new RepeatRequest(guildId, userId, mode), userId);

    public Task<GuildSettingsSnapshot> ExecuteAsync(ulong guildId, ulong userId, CancellationToken cancellationToken) =>
        transport.ReadAsync<GuildSettingsSnapshot>($"settings/{guildId}", guildId, cancellationToken, userId: userId);

    public async Task<GuildSettingsAccess> ReadAsync(ulong guildId, ulong userId, CancellationToken cancellationToken) =>
        (await ExecuteAsync(guildId, userId, cancellationToken)).Access;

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
