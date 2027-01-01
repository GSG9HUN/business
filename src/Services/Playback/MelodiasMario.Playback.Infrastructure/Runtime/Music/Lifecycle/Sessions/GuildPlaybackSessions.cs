using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Infrastructure.Lavalink.Playback;
using CoreSession = MelodiasMario.Playback.Core.Lifecycle.Sessions.PlaybackSession;
using PlayerHandle = MelodiasMario.Playback.Core.Lifecycle.Sessions.PlayerHandle;
using SessionStore = MelodiasMario.Playback.Core.Lifecycle.Sessions.PlaybackSessionStore<MelodiasMario.Playback.Core.AudioEffects.Models.PlaybackFilterState>;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;

/// <summary>Adapts the bot's player references to the single Core session store.</summary>
public sealed class GuildPlaybackSessions
{
    internal LavalinkPlayerRegistry Players { get; } = new();
    internal SessionStore Store
    {
        get;
    }

    public GuildPlaybackSessions()
    {
        Store = new SessionStore(Players);
    }

    internal CoreSession ToCore(PlaybackSession session) =>
        new(session.GuildId, session.Generation,
            Players.Find(session.GuildId, session.Player) ?? new PlayerHandle(session.GuildId));

    internal PlaybackSession? ResolvePlayerSession(CoreSession? session) =>
        session is not null && Players.TryResolve(session.Player) is { } player
            ? new PlaybackSession(session.GuildId, session.Generation, player)
            : null;

    private Func<PlayerHandle?, Task<LeaveResult>> Adapt(Func<ILavalinkPlayer?, Task<LeaveResult>> cleanup) =>
        handle => cleanup(handle is null ? null : Players.Resolve(handle));

    public string GetConnectionPhase(ulong guildId) =>
        Store.GetConnectionPhase(guildId);

    public Guid? GetReadyAttemptId(PlaybackSession session) =>
        Store.GetReadyAttemptId(ToCore(session));

    public PlaybackFilterState? GetConfirmedFilters(ulong guildId) =>
        Store.GetConfirmedFilters(guildId);

    public bool HasPendingFilterChange(PlaybackSession session) =>
        Store.HasPendingFilterChange(ToCore(session));

    public void BeginFilterChange(PlaybackSession session, PlaybackFilterState filters) =>
        Store.BeginFilterChange(ToCore(session), filters);

    public void ConfirmFilters(PlaybackSession session, PlaybackFilterState filters) =>
        Store.ConfirmFilters(ToCore(session), filters);

    public void ConfirmRecoveredFilters(ILavalinkPlayer player, PlaybackFilterState filters) =>
        Store.ConfirmRecoveredFilters(Players.Find(player.GuildId, player)
            ?? throw new PlaybackSessionExpiredException(), filters);

    public float? GetConfirmedVolume(ulong guildId) =>
        Store.GetConfirmedVolume(guildId);

    public void RememberConfirmedVolume(PlaybackSession session, float volume) =>
        Store.RememberConfirmedVolume(ToCore(session), volume);

    public void RememberRecoveryChannels(PlaybackSession session, ulong voiceChannelId, ulong textChannelId) =>
        Store.RememberRecoveryChannels(ToCore(session), voiceChannelId, textChannelId);

    public (ulong VoiceChannelId, ulong TextChannelId)? GetRecoveryChannels(ulong guildId) =>
        Store.GetRecoveryChannels(guildId);

    public void ForgetRecoveryChannels(ulong guildId) =>
        Store.ForgetRecoveryChannels(guildId);

    public PlaybackSession? Capture(ulong guildId, ILavalinkPlayer player) =>
        Players.Find(guildId, player) is { } handle ? ResolvePlayerSession(Store.Capture(guildId, handle)) : null;

    public bool IsCurrent(PlaybackSession session) =>
        Store.IsCurrent(ToCore(session));

    public Task<T> MutateAsync<T>(PlaybackSession session, Func<Task<T>> mutation) =>
        Store.MutateAsync(ToCore(session), mutation);

    public Task<T> RunTransportAsync<T>(PlaybackSession session, Func<Task<T>> transport) =>
        Store.RunTransportAsync(ToCore(session), transport);

    public void BindAttempt(PlaybackSession session, Guid operationId, long queueItemId, string encodedTrack) =>
        Store.BindAttempt(ToCore(session), operationId, queueItemId, encodedTrack);

    public void AbandonAttempt(PlaybackSession session, Guid operationId) =>
        Store.AbandonAttempt(ToCore(session), operationId);

    public void CompleteAttempt(PlaybackSession session, Guid operationId) =>
        Store.CompleteAttempt(ToCore(session), operationId);

    public bool OnTrackEnded(PlaybackSession session, string encodedTrack, Func<Guid, long, Task> callback) =>
        Store.OnTrackEnded(ToCore(session), encodedTrack, callback);

    public async Task<PlaybackSession> JoinAsync(
        ulong guildId,
        Func<Task> prepare,
        Func<Task<ILavalinkPlayer>> join,
        Func<ILavalinkPlayer, Task> validate,
        Func<ILavalinkPlayer?, bool, Task<LeaveResult>> cleanupFailedJoin)
    {
        var session = await Store.JoinAsync(guildId, prepare,
            async () => Players.Bind(guildId, await join().ConfigureAwait(false)),
            handle => validate(Players.Resolve(handle)),
            (handle, invoked) => cleanupFailedJoin(handle is null ? null : Players.Resolve(handle), invoked))
            .ConfigureAwait(false);
        return ResolvePlayerSession(session) ?? throw new PlaybackSessionExpiredException();
    }

    public Task<LeaveResult> LeaveAsync(
        ulong guildId,
        Func<ILavalinkPlayer?, Task<LeaveResult>> cleanup,
        Func<Task>? localCleanup = null) =>
        Store.LeaveAsync(guildId, Adapt(cleanup), localCleanup);

    public Task<LeaveResult> LeaveWithDefaultAudioAsync(ulong guildId, Func<ILavalinkPlayer?, Task<LeaveResult>> cleanup) =>
        Store.LeaveWithDefaultAudioAsync(guildId, Adapt(cleanup));

    public void BeginAttempt(PlaybackSession session, Guid operationId, ControlReservation reservation, bool replace = false) =>
        Store.BeginAttempt(ToCore(session), operationId, reservation, replace);

    public ControlReservation ReserveControl(PlaybackSession session, string operationName) =>
        Store.ReserveControl(ToCore(session), operationName);

    public Task<ControlReservation> ReserveControlAsync(
        PlaybackSession session,
        string operationName,
        CancellationToken cancellationToken = default) =>
        Store.ReserveControlAsync(ToCore(session), operationName, cancellationToken);

    public void ValidateControl(PlaybackSession session, ControlReservation reservation) =>
        Store.ValidateControl(ToCore(session), reservation);

    public void ReleaseControl(ControlReservation reservation) =>
        Store.ReleaseControl(reservation);

    public bool IsAttemptCurrent(
        PlaybackSession session,
        ControlReservation reservation,
        Guid operationId,
        long queueItemId,
        string encodedTrack) =>
        Store.IsAttemptCurrent(ToCore(session), reservation, operationId, queueItemId, encodedTrack);

    public Task<bool> RecoverWithoutPlayerAsync(ulong guildId, Func<Task<bool>> recovery) =>
        Store.RecoverWithoutPlayerAsync(guildId, recovery);

    public Task<LeaveResult> LeaveIfCurrentAsync(PlaybackSession session, Func<ILavalinkPlayer?, Task<LeaveResult>> cleanup) =>
        Store.LeaveIfCurrentAsync(ToCore(session), Adapt(cleanup));

    public Task<LeaveResult> CleanupUnownedPlayerAsync(
        ulong guildId,
        ILavalinkPlayer player,
        Func<ILavalinkPlayer?, Task<LeaveResult>> cleanup) =>
        Store.CleanupUnownedPlayerAsync(guildId, () => Players.Bind(guildId, player), Adapt(cleanup));

    public PlaybackSession? CaptureCurrent(ulong guildId) =>
        ResolvePlayerSession(Store.CaptureCurrent(guildId));

    public string DescribeLifecycleState(ulong guildId) =>
        Store.DescribeLifecycleState(guildId);

    public long? GetReadyQueueItemId(PlaybackSession session) =>
        Store.GetReadyQueueItemId(ToCore(session));

    public Task<LeaveResult>? RetryClosingCleanup(
        ulong guildId,
        Func<ILavalinkPlayer?, Task<LeaveResult>> cleanup) =>
        Store.RetryClosingCleanup(guildId, Adapt(cleanup));

}
