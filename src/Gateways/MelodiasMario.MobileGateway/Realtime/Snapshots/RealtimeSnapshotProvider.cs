using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Public.Realtime.Snapshots.Interface;
using MelodiasMario.MobileGateway.Public.Responses.Guilds;
using MelodiasMario.MobileGateway.Public.Responses.Playback;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.MobileGateway.Snapshots.Playback;
using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;

namespace MelodiasMario.MobileGateway.Realtime.Snapshots;

public sealed class RealtimeSnapshotProvider(
    PlaybackSnapshotService playbackSnapshotService,
    PlaybackOwnerClient playback,
    QueueSnapshotService queueSnapshot) : IRealtimeSnapshotProvider
{
    public async Task<PlaybackStatusResponse> GetPlaybackSnapshotAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        return await playbackSnapshotService.GetSnapshotAsync(guildId, null, cancellationToken);
    }

    public async Task<int?> GetVolumePercentAsync(ulong guildId, CancellationToken cancellationToken) =>
        (await playback.StateAsync(guildId, cancellationToken)).VolumePercent;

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
