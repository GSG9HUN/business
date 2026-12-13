using API.Mapping;
using API.Realtime.Snapshots.Interface;
using API.Responses.Guilds;
using API.Responses.Playback;
using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;

namespace API.Realtime.Snapshots;

public sealed class RealtimeSnapshotProvider(
    PlaybackSnapshotService playbackSnapshotService,
    PlaybackOwnerClient playback,
    QueueSnapshotService queueSnapshot) : IRealtimeSnapshotProvider
{
    public async Task<PlaybackStatusResponse> GetPlaybackSnapshotAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        return await playbackSnapshotService.GetSnapshotAsync(guildId, null, cancellationToken);
    }

    public Task<QueueResponse> GetQueueSnapshotAsync(ulong guildId, CancellationToken cancellationToken = default) =>
        queueSnapshot.ReadAsync(guildId, cancellationToken);

    public async Task<GuildBotStatusResponse> GetGuildBotStatusSnapshotAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        var status = (await playback.GetByGuildIdsAsync([guildId], cancellationToken)).GetValueOrDefault(guildId);
        return GuildResponseMapper.MapBotStatus(status);
    }
}
