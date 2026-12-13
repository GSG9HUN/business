using System.Collections.Concurrent;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.Lifecycle.Internal;

/// <summary>Restores only a current gateway session within its bounded reconnect window.</summary>
public sealed class DiscordPlaybackRecoveryService(
    IDiscordVoiceTransport transport,
    IPlaybackStartSessions sessions,
    ILifecycleSessions lifecycle,
    IPersistentVoiceRepository guildDataRepository,
    TimeProvider clock)
{
    private readonly ConcurrentDictionary<ulong, VoiceRecoveryTarget> _targets = new();
    private readonly ConcurrentDictionary<ulong, VoiceRecoveryWindow> _windows = new();
    private readonly ConcurrentDictionary<ulong, SemaphoreSlim> _gates = new();

    /// <summary>
    /// Remembers the current player and channel as the permitted gateway recovery target.
    /// </summary>
    /// <param name="session">The captured player generation whose ownership must remain current.</param>
    /// <param name="channelId">The channel id supplied for this operation.</param>
    public void Remember(PlaybackSession session, ulong channelId)
    {
        if (channelId == 0 || !sessions.IsCurrent(session) || transport.GetSessionId(session.Player) is not { Length: > 0 } node)
        {
            return;
        }

        _targets[session.GuildId] = new VoiceRecoveryTarget(session, channelId, node);
        _windows.TryRemove(session.GuildId, out _);
    }

    /// <summary>
    /// Opens a bounded recovery window for remembered sessions after a new gateway session.
    /// </summary>
    /// <param name="guildIds">The guild ids supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task OnSessionCreatedAsync(IEnumerable<ulong> guildIds)
    {
        var jobs = new List<Task>();

        foreach (var guildId in guildIds)
        {
            using var settingsDeadline = new CancellationTokenSource(transport.JoinDeadline);
            var settings = await guildDataRepository.GetTwentyFourSevenSettingsAsync(guildId, settingsDeadline.Token);

            if (settings.IsEnabled)
            {
                continue;
            }

            if (!_targets.TryGetValue(guildId, out var target)
                || !sessions.IsCurrent(target.Session))
            {
                continue;
            }

            _windows[guildId] = new VoiceRecoveryWindow(target.Session.Generation, clock.GetUtcNow() + transport.JoinDeadline);
            jobs.Add(RecoverAsync(target, forceVoiceUpdate: false));
        }

        await Task.WhenAll(jobs);
    }

    /// <summary>
    /// Updates a remembered channel or requests disconnect recovery inside the active window.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="channelId">The channel id supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task OnBotVoiceStateUpdatedAsync(ulong guildId, ulong? channelId)
    {
        using var settingsDeadline = new CancellationTokenSource(transport.JoinDeadline);
        var settings = await guildDataRepository.GetTwentyFourSevenSettingsAsync(guildId, settingsDeadline.Token);

        if (settings.IsEnabled)
        {
            return;
        }

        if (!_targets.TryGetValue(guildId, out var target)
            || !sessions.IsCurrent(target.Session))
        {
            return;
        }

        if (channelId is > 0)
        {
            var channels = lifecycle.GetRecoveryChannels(guildId);

            if (channels is { } remembered)
            {
                lifecycle.RememberRecoveryChannels(target.Session, channelId.Value, remembered.TextChannelId);
            }

            // Keep the recovery destination current after a channel move.

            if (channelId.Value != target.ChannelId)
            {
                _targets.TryUpdate(guildId, target with
                {
                    ChannelId = channelId.Value
                }, target);
            }

            return;
        }

        // An ordinary voice disconnect must not automatically trigger rejoin.
        // Only react during the bounded gateway recovery window.

        if (!_windows.TryGetValue(guildId, out var window)
            || window.Generation != target.Session.Generation
            || window.Until <= clock.GetUtcNow())
        {
            return;
        }

        await RecoverAsync(target, forceVoiceUpdate: true);
    }

    /// <summary>
    /// Serializes guild recovery and restores remembered voice state while session ownership remains valid.
    /// </summary>
    /// <param name="target">The target supplied for this operation.</param>
    /// <param name="forceVoiceUpdate">Whether recovery requests fresh voice state even if the player reports connected.</param>
    /// <returns>A task representing completion of this operation.</returns>
    private async Task RecoverAsync(VoiceRecoveryTarget target, bool forceVoiceUpdate)
    {
        var session = target.Session;
        var gate = _gates.GetOrAdd(session.GuildId, static _ => new SemaphoreSlim(1, 1));
        using var deadline = new CancellationTokenSource(transport.JoinDeadline);
        var ct = deadline.Token;
        var entered = false;
        ControlReservation? reservation = null;
        try
        {
            await gate.WaitAsync(ct);
            entered = true;

            if (!sessions.IsCurrent(session))
            {
                return;
            }

            if (!await transport.IsRegisteredAsync(session, ct)
                || (await guildDataRepository.GetTwentyFourSevenSettingsAsync(session.GuildId, ct)).IsEnabled)
            {
                return;
            }

            reservation = await sessions.ReserveControlAsync(session, "GatewayVoiceRecovery", ct);
            EnsureCurrent(target, reservation);
            var connected = await RefreshAsync(target, reservation, ct);

            if (connected && !forceVoiceUpdate)
            {
                return;
            }

            await sessions.RunTransportAsync(session, async () =>
            {
                EnsureCurrent(target, reservation);
                // Matches the current Join defaults: selfDeaf=false, selfMute=false.
                // Fresh Discord voice events are forwarded by the SDK to Lavalink.
                await transport.SendVoiceUpdateAsync(session, target.ChannelId, ct);
                return true;
            });

            while (true)
            {
                if (await RefreshAsync(target, reservation, ct))
                {
                    return;
                }

                await Task.Delay(500, ct);
            }

        }
        catch (PlaybackSessionExpiredException)
        {
            // A newer session now owns the player.
        }
        catch (Exception exception)
        {
            transport.ReportFailure(session.GuildId, exception);
        }
        finally
        {
            if (reservation is not null)
            {
                sessions.ReleaseControl(reservation);
            }

            if (entered)
            {
                gate.Release();
            }
        }
    }

    /// <summary>
    /// Refreshes player state under the current reservation and reports voice connection readiness.
    /// </summary>
    /// <param name="target">The target supplied for this operation.</param>
    /// <param name="reservation">The caller&apos;s exclusive control reservation, when one is supplied.</param>
    /// <param name="ct">The cancellation request for waiting and supported downstream operations.</param>
    /// <returns>A task yielding whether the requested check or operation succeeded.</returns>
    private Task<bool> RefreshAsync(VoiceRecoveryTarget target, ControlReservation reservation, CancellationToken ct)
    {
        return sessions.RunTransportAsync(target.Session, async () =>
        {
            EnsureCurrent(target, reservation);
            var connected = await transport.RefreshAsync(target.Session.Player, ct);
            EnsureCurrent(target, reservation);
            return connected;
        });
    }

    /// <summary>
    /// Rejects a recovery target that no longer owns the reservation, generation, or remembered node session.
    /// </summary>
    /// <param name="target">The target supplied for this operation.</param>
    /// <param name="reservation">The caller&apos;s exclusive control reservation, when one is supplied.</param>
    private void EnsureCurrent(VoiceRecoveryTarget target, ControlReservation reservation)
    {
        sessions.ValidateControl(target.Session, reservation);

        if (!_targets.TryGetValue(target.Session.GuildId, out var current)
            || !ReferenceEquals(current, target)
            || transport.GetSessionId(target.Session.Player) != target.NodeSessionId)
        {
            throw new PlaybackSessionExpiredException();
        }
    }
}
