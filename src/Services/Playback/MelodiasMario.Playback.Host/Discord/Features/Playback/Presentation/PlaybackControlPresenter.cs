using System.Globalization;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;

/// <summary>Maps control outcomes to localized Discord and mobile responses.</summary>
public sealed class PlaybackControlPresenter(
    ILocalizationService localizationService,
    ILogger<PlaybackControlPresenter> logger)
{
    public PlaybackControlResult NowPlaying(ulong guildId, PlaybackControlOutcome outcome)
    {
        if (outcome.Status != PlaybackControlStatus.Information || outcome.Track is not { } track)
        {
            return Reject(guildId, outcome, LocalizationKeys.NowPlayingCommandNoTrack);
        }

        var duration = track.IsLiveStream
            ? localizationService.Get(guildId, LocalizationKeys.PlaybackDetailsLive)
            : FormatPlaybackTimestamp(track.Duration);
        return PlaybackControlResult.Information(localizationService.Get(guildId, LocalizationKeys.NowPlayingDesignBody,
            DiscordTextSanitizer.EscapeMentions(track.Title), DiscordTextSanitizer.EscapeMentions(track.Author),
            $"`{FormatPlaybackTimestamp(track.Position)} / {duration}`", FormatVolume(track.VolumePercent)));
    }

    public PlaybackControlResult PauseState(ulong guildId, PlaybackControlOutcome outcome, bool paused)
    {
        if (outcome.Status == PlaybackControlStatus.PersistencePending)
        {
            return Pending(guildId, outcome);
        }

        if (outcome.Status != PlaybackControlStatus.Applied || outcome.Track is not { } track)
        {
            return Reject(guildId, outcome, paused ? LocalizationKeys.PauseCommandError : LocalizationKeys.ResumeCommandError);
        }

        var displayName = DiscordTextSanitizer.EscapeMentions($"{track.Author} - {track.Title}");
        var key = paused ? LocalizationKeys.PauseCommandResponse : LocalizationKeys.ResumeCommandResponse;
        return PlaybackControlResult.Succeeded(localizationService.Get(guildId, key, displayName)) with
        {
            TrackDisplayName = displayName,
            ResponseTitleKey = paused ? LocalizationKeys.ResponsePauseTitle : LocalizationKeys.ResponseResumeTitle
        };
    }

    public PlaybackControlResult Volume(ulong guildId, PlaybackControlOutcome outcome)
    {
        if (outcome.Status == PlaybackControlStatus.PersistencePending)
        {
            return Pending(guildId, outcome);
        }

        if (outcome.VolumePercent is not { } percent)
        {
            return Reject(guildId, outcome);
        }

        if (outcome.Status == PlaybackControlStatus.Information)
        {
            return PlaybackControlResult.Information(localizationService.Get(guildId,
                LocalizationKeys.VolumeCommandCurrent, FormatVolume(percent)));
        }

        var amplification = percent > 100
            ? localizationService.Get(guildId, LocalizationKeys.VolumeCommandAmplified)
            : string.Empty;
        return PlaybackControlResult.Succeeded(localizationService.Get(guildId,
            LocalizationKeys.VolumeCommandResponse, (int)percent, amplification));
    }

    /// <summary>Preserves the command-specific response and relative boundary notice.</summary>
    public PlaybackControlResult Position(ulong guildId, string commandName, PlaybackControlOutcome outcome)
    {
        if (outcome.Status == PlaybackControlStatus.PersistencePending)
        {
            return Pending(guildId, outcome);
        }

        if (outcome.Status != PlaybackControlStatus.Applied || outcome.Track is not { } track)
        {
            return Reject(guildId, outcome);
        }

        var displayName = DiscordTextSanitizer.EscapeMentions($"{track.Author} - {track.Title}");
        var clamped = outcome.WasClamped
            ? localizationService.Get(guildId, LocalizationKeys.SeekCommandClamped)
            : string.Empty;
        var response = localizationService.Get(guildId, $"{commandName}_command_response", displayName,
            FormatPlaybackTimestamp(track.Position), FormatPlaybackTimestamp(track.Duration), clamped);
        return PlaybackControlResult.Succeeded(response) with
        {
            TrackDisplayName = displayName
        };
    }

    internal static string FormatPlaybackTimestamp(TimeSpan value) =>
        value.TotalHours >= 1
            ? $"{(long)value.TotalHours:D2}:{value.Minutes:D2}:{value.Seconds:D2}"
            : $"{(long)value.TotalMinutes:D2}:{value.Seconds:D2}";

    private static string FormatVolume(float percent) => percent.ToString("0.##", CultureInfo.InvariantCulture);

    private PlaybackControlResult Pending(ulong guildId, PlaybackControlOutcome outcome)
    {
        logger.LogWarning(outcome.Failure, "Playback change acknowledged but persistence unconfirmed. Guild={GuildId}", guildId);
        return PlaybackControlResult.Warning(localizationService.Get(guildId, LocalizationKeys.PlaybackControlPending))
            with
        {
            ResponseTitleKey = LocalizationKeys.ResponsePlaybackPendingTitle
        };
    }

    private PlaybackControlResult Reject(ulong guildId, PlaybackControlOutcome outcome, string? noTrackKey = null)
    {
        if (outcome.Failure is not null)
        {
            logger.LogWarning(outcome.Failure, "Playback control failed. Guild={GuildId} Status={Status}", guildId, outcome.Status);
        }

        var key = outcome.Status switch
        {
            PlaybackControlStatus.Disconnected => ValidationErrorKeys.BotIsNotConnectedError,
            PlaybackControlStatus.WrongVoiceChannel => LocalizationKeys.PlaybackWrongVoiceChannel,
            PlaybackControlStatus.NoTrack => noTrackKey ?? LocalizationKeys.NowPlayingCommandNoTrack,
            PlaybackControlStatus.InvalidPosition => LocalizationKeys.SeekCommandInvalid,
            PlaybackControlStatus.PositionOutsideTrack => LocalizationKeys.SeekCommandOutsideTrack,
            PlaybackControlStatus.TrackNotSeekable => LocalizationKeys.SeekCommandUnsupported,
            PlaybackControlStatus.FilterChangePending => LocalizationKeys.FiltersCommandOutcomeUnknown,
            PlaybackControlStatus.InvalidVolume => LocalizationKeys.VolumeCommandInvalid,
            PlaybackControlStatus.Unsupported => LocalizationKeys.PlaybackAudioUnsupported,
            PlaybackControlStatus.Busy => ValidationErrorKeys.PlaybackBusy,
            PlaybackControlStatus.Superseded => ValidationErrorKeys.PlaybackSuperseded,
            PlaybackControlStatus.OutcomeUnknown => LocalizationKeys.PlaybackAudioOutcomeUnknown,
            _ => ValidationErrorKeys.LavalinkError
        };
        return PlaybackControlResult.Failed(localizationService.Get(guildId, key), key);
    }
}
