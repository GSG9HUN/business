using Lavalink4NET.Extensions;
using Lavalink4NET.Players;
using Lavalink4NET;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Infrastructure.Lavalink.Playback;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

/// <summary>Bridges the SDK and the active bot's node, filter, validation and cleanup services.</summary>
public sealed class LavalinkPlaybackAdapter(
    IAudioService audioService,
    LavalinkPlayerRegistry players,
    PlayerConnectionRetryPolicy retry,
    Func<CancellationToken, Task> prepare,
    Func<ILavalinkPlayer, CancellationToken, Task<bool>> validate,
    Func<ILavalinkPlayer, CancellationToken, Task> restoreFilters,
    Func<ulong, ILavalinkPlayer?, bool, Task<LeaveResult>> cleanup) : IPlayerConnection
{
    public Task PrepareAsync(CancellationToken cancellationToken) => prepare(cancellationToken);

    public async Task<ILavalinkPlayer?> GetPlayerAsync(ulong guildId, CancellationToken cancellationToken) =>
        await audioService.Players.GetPlayerAsync(guildId, cancellationToken).ConfigureAwait(false);

    public async Task<PlayerHandle> JoinAsync(ulong guildId, ulong channelId, CancellationToken cancellationToken)
    {
        var player = await audioService.Players.JoinAsync(guildId, channelId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        return players.Bind(guildId, player ?? throw new InvalidOperationException("Join returned no player."));
    }

    public Task WaitUntilReadyAsync(PlayerHandle handle, CancellationToken cancellationToken) =>
        retry.WaitUntilReadyAsync(audioService, handle.GuildId, players.Resolve(handle), validate, cancellationToken);

    public async Task RestoreAsync(PlayerHandle handle, float? volume, CancellationToken cancellationToken)
    {
        var player = players.Resolve(handle);
        if (volume is { } confirmed && player is LavalinkPlayer writable)
        {
            await writable.SetVolumeAsync(confirmed, cancellationToken).ConfigureAwait(false);
        }

        await restoreFilters(player, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> IsRegisteredAsync(PlayerHandle handle, CancellationToken cancellationToken)
    {
        var registered = await GetPlayerAsync(handle.GuildId, cancellationToken).ConfigureAwait(false);
        return registered is not null && ReferenceEquals(players.TryResolve(handle), registered);
    }

    public Task<bool> ValidateAsync(PlayerHandle handle, CancellationToken cancellationToken) =>
        validate(players.Resolve(handle), cancellationToken);

    public Task<LeaveResult> CleanupAsync(ulong guildId, PlayerHandle? handle, bool joinInvoked) =>
        cleanup(guildId, handle is null ? null : players.Resolve(handle), !joinInvoked);

    /// <summary>Falls back to remote evidence only for a complete, unchanged voice identity.</summary>
    public static async Task<bool> IsVoiceConnectedAsync(ILavalinkPlayer connection, IPlaybackRecoveryProbe remoteProbe,
        ILogger logger, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (connection.ConnectionState.IsConnected)
        {
            return true;
        }

        var voice = ReadVoice(connection);
        if (voice is null)
        {
            return false;
        }

        try
        {
            if (await voice.ConfirmAsync(remoteProbe, () => ReadVoice(connection), cancellationToken))
            {
                logger.LogWarning("Voice connection confirmed by REST while SDK reports disconnected. " + "Guild={GuildId} VoiceChannelId={VoiceChannelId}", connection.GuildId, voice.ChannelId);
                return true;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "REST voice confirmation failed. Guild={GuildId}", connection.GuildId);
        }

        return false;
    }

    private static VoiceConnection? ReadVoice(ILavalinkPlayer connection) =>
        connection is LavalinkPlayer player
            ? new VoiceConnection(player.SessionId, player.GuildId, player.VoiceState.SessionId, player.VoiceChannelId)
            : null;
}
