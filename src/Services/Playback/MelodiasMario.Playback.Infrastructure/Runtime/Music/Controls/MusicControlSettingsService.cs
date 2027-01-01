using DSharpPlus;
using DSharpPlus.Entities;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.UseCases;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.BotControl;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.Controls;

/// <summary>Coordinates durable guild controls, track-scoped votes, empty-channel leave and read-only status.</summary>
/// <param name="settings">Stores guild opt-in voting and DJ roles.</param>
/// <param name="guildSettings">Reads the independent 24/7 preference.</param>
/// <param name="queue">Reads authoritative requester and waiting-track information.</param>
/// <param name="sessions">Owns player and track-attempt identity.</param>
/// <param name="client">Provides the current gateway voice membership.</param>
/// <param name="leaveVoiceChannelUseCase">Executes the established full leave path.</param>
/// <param name="localization">Resolves all user-visible text.</param>
/// <param name="logger">Records background control and notification failures.</param>
/// <param name="playbackStateRepository">Publishes expiring read-only mobile vote counts.</param>
/// <param name="notifications">Owns background response styling, delivery and text fallback.</param>
/// <param name="skipVoting">Holds the active listener votes for each playback attempt.</param>
/// <param name="configureMusicUseCase">Checks and saves configuration changes.</param>
/// <param name="getMusicStatusUseCase">Reads the queue and node status.</param>
/// <param name="countdown">Tracks uninterrupted empty listening time.</param>
public sealed class MusicControlSettingsService(
    EmptyChannelCountdown countdown,
    ConfigureMusicUseCase configureMusicUseCase,
    GetMusicStatusUseCase getMusicStatusUseCase,
    SkipVoting skipVoting,
    IMusicSettingsRepository settings,
    IPersistentVoiceRepository guildSettings,
    IQueueRepository queue,
    GuildPlaybackSessions sessions,
    DiscordClient client,
    LeaveVoiceChannelUseCase leaveVoiceChannelUseCase,
    ILocalizationService localization,
    ILogger<MusicControlSettingsService> logger,
    ITrackNotificationService notifications,
    IPlaybackStateRepository playbackStateRepository)
{

    /// <summary>Cancels an empty-channel countdown immediately when persistent voice is enabled.</summary>
    public void CancelEmptyCountdown(ulong guildId)
    {
        countdown.Cancel(guildId);
    }

    /// <summary>Observes gateway membership so even a brief returning listener cancels the countdown.</summary>
    public void OnVoiceStateChanged(ulong guildId, ulong userId, ulong? beforeChannelId, ulong? afterChannelId)
    {
        var session = sessions.CaptureCurrent(guildId);

        if (session is null)
        {
            countdown.Cancel(guildId);
            skipVoting.Forget(guildId);
            return;
        }

        if (afterChannelId == session.Player.VoiceChannelId
            && client.Guilds.TryGetValue(guildId, out var guild)
            && (!guild.Members.TryGetValue(userId, out var member) || !member.IsBot))
        {
            countdown.Cancel(guildId);
        }

        if (beforeChannelId == session.Player.VoiceChannelId
            && afterChannelId != beforeChannelId)
        {
            skipVoting.Depart(guildId, session.Generation, userId);
        }
    }

    /// <summary>Checks and records a vote under the caller's exclusive skip reservation.</summary>
    /// <returns>Null when skip is approved; otherwise a localized response without advancing playback.</returns>
    public async Task<PlaybackControlResult?> EvaluateSkipAsync(
        PlaybackSession session,
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken,
        bool requireVoting = false)
    {
        var config = await settings.GetAsync(session.GuildId, cancellationToken);

        if (!config.VoteSkipEnabled)
        {
            skipVoting.Forget(session.GuildId);
            return requireVoting
                ? PlaybackControlResult.Failed("Voting disabled.", ValidationErrorKeys.PlaybackSuperseded) : null;
        }

        var humans = await GetListenersAsync(session, cancellationToken);

        if (member is null || !humans.ContainsKey(member.Id))
        {
            return PlaybackControlResult.Failed("Not a current listener.", LocalizationKeys.PlaybackWrongVoiceChannel);
        }

        var attempt = sessions.GetReadyAttemptId(session);
        var itemId = sessions.GetReadyQueueItemId(session);

        if (attempt is null || itemId is null)
        {
            return PlaybackControlResult.Failed("No ready track.", LocalizationKeys.SkipCommandError);
        }

        var item = await queue.GetByIdAsync(itemId.Value, cancellationToken);
        var actor = await message.Channel.Guild.GetMemberAsync(member.Id).WaitAsync(cancellationToken);
        var direct = SkipVoting.CanSkipWithoutVoting(config.VoteSkipEnabled,
            item?.GuildId == session.GuildId ? item.RequestedBy : null, member.Id, config.DjRoleId,
            actor.ToDiscordMember().Roles.Select(role => role.Id));

        if (!sessions.IsCurrent(session)
            || sessions.GetReadyAttemptId(session) != attempt)
        {
            return PlaybackControlResult.Failed("Track changed.", ValidationErrorKeys.PlaybackSuperseded);
        }

        if (direct)
        {
            return null;
        }

        var (count, required) = skipVoting.RegisterVote(session.GuildId, session.Generation, attempt.Value, humans.Keys, member.Id);
        await PublishVotesAsync(session, attempt.Value, itemId.Value, humans.Keys, true, cancellationToken);
        return count >= required ? null : PlaybackControlResult.Succeeded(localization.Get(
            session.GuildId, LocalizationKeys.MusicVoteProgress, count, required));
    }

    /// <summary>Protects direct queue jumps from bypassing voting without turning a vote into a multi-track jump.</summary>
    public async Task<bool> CanSkipDirectlyAsync(
        PlaybackSession session,
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken token)
    {
        var config = await settings.GetAsync(session.GuildId, token);

        if (!config.VoteSkipEnabled)
        {
            return true;
        }

        if (member is null)
        {
            return false;
        }

        var actor = await message.Channel.Guild.GetMemberAsync(member.Id).WaitAsync(token);

        if (config.DjRoleId is { } roleId
            && actor.ToDiscordMember().Roles.Any(role => role.Id == roleId))
        {
            return true;
        }

        var itemId = sessions.GetReadyQueueItemId(session);
        var item = itemId.HasValue ? await queue.GetByIdAsync(itemId.Value, token) : null;
        return item?.GuildId == session.GuildId && SkipVoting.IsRequester(item.RequestedBy, member.Id);
    }

    /// <summary>Reads or changes guild settings; mutations require Manage Guild but do not require an active player.</summary>
    public async Task<PlaybackControlResult> ConfigureAsync(
        IDiscordMessage message,
        string arguments,
        CancellationToken cancellationToken = default)
    {
        var guildId = message.Channel.Guild.Id;
        var (current, changed, error) = await configureMusicUseCase.ExecuteAsync(guildId, message.Author.Id, arguments, cancellationToken);
        if (current is null)
        {
            var key = error switch
            {
                "InvalidGuildSettings" or "UnknownGuildRole" => LocalizationKeys.MusicConfigUsage,
                "GuildSettingsUnavailable" => LocalizationKeys.MusicConfigUnavailable,
                "PremiumRequired" => LocalizationKeys.MusicConfigPremiumRequired,
                _ => LocalizationKeys.MusicConfigForbidden
            };
            return PlaybackControlResult.Failed(error ?? "Invalid settings.", key);
        }

        return PlaybackControlResult.Information(localization.Get(guildId, LocalizationKeys.MusicConfigResponse,
            Enabled(guildId, current.VoteSkipEnabled), Role(guildId, current.DjRoleId))) with
        {
            IsInformational = !changed
        };
    }

    /// <summary>Performs one maintenance pass using the existing five-second recovery worker lifetime.</summary>
    public async Task MaintainAsync(
        ulong guildId,
        Func<IDiscordMessage, IDiscordMember, Guid, Task<PlaybackControlResult>> skip,
        CancellationToken cancellationToken)
    {
        var session = sessions.CaptureCurrent(guildId);

        if (session is null)
        {
            skipVoting.Forget(guildId);
            countdown.Cancel(guildId);
            return;
        }

        var config = await guildSettings.GetTwentyFourSevenSettingsAsync(guildId, cancellationToken);
        var humans = await GetListenersAsync(session, cancellationToken);
        var channels = sessions.GetRecoveryChannels(guildId);
        var attempt = sessions.GetReadyAttemptId(session);
        var queueItemId = sessions.GetReadyQueueItemId(session);
        var controls = await settings.GetAsync(guildId, cancellationToken);

        if (attempt.HasValue && queueItemId.HasValue)
        {
            await PublishVotesAsync(
                session, attempt.Value, queueItemId.Value, humans.Keys, controls.VoteSkipEnabled, cancellationToken);
        }

        if (config.IsEnabled || humans.Count > 0)
        {
            countdown.Cancel(guildId);
        }
        else
        {
            if (countdown.IsDue(guildId, session.Generation))
            {
                var result = await leaveVoiceChannelUseCase.ExecuteAsync(guildId, async token =>
                    sessions.IsCurrent(session)
                        && (await GetListenersAsync(session, token)).Count == 0
                        && sessions.IsCurrent(session)
                        && countdown.StillDue(guildId, session.Generation),
                    cancellationToken);

                if (result is not null)
                {
                    skipVoting.Forget(guildId);
                    countdown.Cancel(guildId);

                    logger.LogInformation("Empty-channel leave completed. Guild={GuildId} Complete={Complete}",
                        guildId, result.FullySucceeded);

                    if (result.FullySucceeded && channels is { } remembered)
                    {
                        var channel = await client.GetChannelAsync(remembered.TextChannelId).WaitAsync(cancellationToken);
                        await notifications.NotifyMusicControlAsync(channel, guildId,
                            localization.Get(guildId, LocalizationKeys.MusicEmptyLeave), false, cancellationToken);
                    }

                    return;
                }
            }
        }

        if (!controls.VoteSkipEnabled || !attempt.HasValue || sessions.GetReadyAttemptId(session) != attempt
            || skipVoting.Snapshot(guildId, session.Generation, attempt.Value, humans.Keys).Voter is not { } voter)
        {
            return;
        }

        if (channels is not { } target)
        {
            return;
        }

        var text = await client.GetChannelAsync(target.TextChannelId).WaitAsync(cancellationToken);
        var actor = humans[voter];
        var message = new BotControlDiscordMessage(new DiscordChannelWrapper(text), new DiscordUserWrapper(actor));
        var outcome = await skip(message, new DiscordMemberWrapper(actor), attempt.Value);

        if (outcome.Success)
        {
            await notifications.NotifyMusicControlAsync(text, guildId, outcome.Message, true, cancellationToken);
        }
    }

    /// <summary>Returns a localized read-only view without requiring a voice connection.</summary>
    public async Task<PlaybackControlResult> StatusAsync(IDiscordMessage message, CancellationToken cancellationToken = default)
    {
        var guildId = message.Channel.Guild.Id;
        var status = await getMusicStatusUseCase.ExecuteAsync(guildId, async (captured, token) =>
        {
            var active = sessions.ResolvePlayerSession(captured) ?? throw new InvalidOperationException("Superseded playback.");
            await active.Player.ApiClient.RetrieveServerInformationAsync(token);
        }, cancellationToken);
        if (status is null)
        {
            return PlaybackControlResult.Failed("Session changed.", ValidationErrorKeys.PlaybackSuperseded);
        }

        var healthKey = status.Value.Health switch
        {
            MusicHealth.Ready => LocalizationKeys.MusicStatusReady,
            MusicHealth.Unavailable => LocalizationKeys.MusicStatusUnavailable,
            _ => LocalizationKeys.MusicStatusUnchecked
        };
        return PlaybackControlResult.Information(localization.Get(guildId, LocalizationKeys.MusicStatusDesignBody,
            localization.Get(guildId, "music_connection_" + sessions.GetConnectionPhase(guildId)),
            localization.Get(guildId, healthKey), status.Value.Waiting));
    }

    /// <summary>Publishes a fresh eligible count without persisting voter identities or reviving a prior attempt.</summary>
    private async Task PublishVotesAsync(
        PlaybackSession session,
        Guid attempt,
        long queueItemId,
        IEnumerable<ulong> listeners,
        bool enabled,
        CancellationToken cancellationToken)
    {
        var humanIds = listeners.ToHashSet();

        await sessions.MutateAsync(session, async () =>
        {
            if (sessions.GetReadyAttemptId(session) != attempt)
            {
                return false;
            }

            if (!enabled)
            {
                skipVoting.Forget(session.GuildId);
            }

            var snapshot = skipVoting.Snapshot(session.GuildId, session.Generation, attempt, humanIds);

            await playbackStateRepository.SetSkipVotesAsync(
                session.GuildId, queueItemId, enabled ? snapshot.Count : null,
                enabled ? snapshot.Required : null, cancellationToken);
            return true;
        });
    }

    /// <summary>Reads human voice participants from the current gateway snapshot; unknown guild state fails closed.</summary>
    private async Task<Dictionary<ulong, DiscordMember>> GetListenersAsync(PlaybackSession session, CancellationToken token)
    {
        if (!client.Guilds.TryGetValue(session.GuildId, out var guild))
        {
            throw new InvalidOperationException("Guild voice state unavailable.");
        }

        var result = new Dictionary<ulong, DiscordMember>();

        foreach (var entry in guild.VoiceStates)
        {
            if (entry.Value.ChannelId != session.Player.VoiceChannelId)
            {
                continue;
            }

            var member = guild.Members.GetValueOrDefault(entry.Key)
                ?? await guild.GetMemberAsync(entry.Key).WaitAsync(token);

            if (!member.IsBot)
            {
                result[member.Id] = member;
            }
        }

        return result;
    }

    /// <summary>Formats a boolean with the guild's catalog.</summary>
    private string Enabled(ulong guildId, bool enabled) => localization.Get(guildId, enabled ? "music_enabled" : "music_disabled");

    /// <summary>Formats an optional configured role.</summary>
    private string Role(ulong guildId, ulong? roleId) => roleId is { } id ? $"<@&{id}>"
        : localization.Get(guildId, LocalizationKeys.PlaybackDetailsNone);
}
