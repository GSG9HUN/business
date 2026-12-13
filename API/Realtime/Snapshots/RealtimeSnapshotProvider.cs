using API.Mapping;
using API.Realtime.Snapshots.Interface;
using API.Responses.Guilds;
using API.Responses.Playback;
using API.Services.Playback;
using API.Snapshots.Playback.Interface;
using DC_bot.Interface.Service.Persistence.GuildBotStatus;
using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;

namespace API.Realtime.Snapshots;

/// <summary>
/// Assembles realtime queue, playback, and bot presence snapshots from persistence contracts.
/// </summary>
/// <param name="playbackSnapshotService">The injected playback snapshot service dependency.</param>
/// <param name="guildBotStatusRepository">The injected persistence contract used by this operation.</param>
/// <param name="queueSnapshot">Shared mobile queue reader.</param>
public sealed class RealtimeSnapshotProvider(
    IPlaybackSnapshotService playbackSnapshotService,
    IGuildBotStatusRepository guildBotStatusRepository,
    QueueSnapshotService queueSnapshot) : IRealtimeSnapshotProvider
{

    /// <summary>
    /// Reads the shared playback snapshot for a guild.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The computed get playback snapshot result.</returns>
    public async Task<PlaybackStatusResponse> GetPlaybackSnapshotAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        return await playbackSnapshotService.GetSnapshotAsync(guildId, null, cancellationToken);
    }

    /// <summary>
    /// Reads persisted queued items and maps them to a guild queue snapshot.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The computed get queue snapshot result.</returns>
    public Task<QueueResponse> GetQueueSnapshotAsync(ulong guildId, CancellationToken cancellationToken = default) =>
        queueSnapshot.ReadAsync(guildId, cancellationToken);

    /// <summary>
    /// Reads persisted bot presence and maps missing status to disconnected defaults.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The computed get guild bot status snapshot result.</returns>
    public async Task<GuildBotStatusResponse> GetGuildBotStatusSnapshotAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        var statuses = await guildBotStatusRepository.GetByGuildIdsAsync([guildId], cancellationToken);
        return GuildResponseMapper.MapBotStatus(statuses.GetValueOrDefault(guildId));
    }
}
