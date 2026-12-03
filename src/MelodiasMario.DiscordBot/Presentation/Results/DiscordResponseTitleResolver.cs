using MelodiasMario.Configuration;
using MelodiasMario.Constants;
using MelodiasMario.Interface.Discord;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Presentation.Results;

/// <summary>Maps stable outcome and command keys to localized response titles without changing severity.</summary>
/// <param name="botSettings">Supplies the configured text-command prefix.</param>
public sealed class DiscordResponseTitleResolver(IOptions<BotSettings>? botSettings = null)
{
    private const string DefaultCommandPrefix = "!";
    private const int CommandTokenCount = 2;

    private static readonly IReadOnlyDictionary<string, string> CommandTitleKeys =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [CommandNames.NowPlaying] = LocalizationKeys.ResponseNowPlayingTitle,
            [CommandNames.Volume] = LocalizationKeys.ResponseVolumeTitle,
            [CommandNames.Filters] = LocalizationKeys.ResponseFiltersTitle,
            [CommandNames.BassBoost] = LocalizationKeys.ResponseFiltersTitle,
            [CommandNames.Speed] = LocalizationKeys.ResponseFiltersTitle,
            [CommandNames.Pitch] = LocalizationKeys.ResponseFiltersTitle,
            [CommandNames.Karaoke] = LocalizationKeys.ResponseFiltersTitle,
            [CommandNames.MusicStatus] = LocalizationKeys.ResponseMusicStatusTitle,
            [CommandNames.MusicConfig] = LocalizationKeys.ResponseMusicSettingsTitle,
            [CommandNames.SearchPicker] = LocalizationKeys.ResponseSearchPickerTitle,
            [CommandNames.Autoplay] = LocalizationKeys.ResponseAutoplayTitle,
            [CommandNames.Lyrics] = LocalizationKeys.ResponseLyricsTitle,
            [CommandNames.Favorite] = LocalizationKeys.ResponseFavoritesTitle,
            [CommandNames.Recommendations] = LocalizationKeys.ResponseRecommendationsTitle,
            [CommandNames.Remove] = LocalizationKeys.ResponseQueueTitle,
            [CommandNames.Move] = LocalizationKeys.ResponseQueueTitle,
            [CommandNames.SkipTo] = LocalizationKeys.ResponseQueueTitle,
            [CommandNames.QueueFind] = LocalizationKeys.ResponseQueueSearchTitle,
            [CommandNames.Skip] = LocalizationKeys.ResponseSkipTitle,
            [CommandNames.Seek] = LocalizationKeys.ResponseSeekTitle,
            [CommandNames.Forward] = LocalizationKeys.ResponseSeekTitle,
            [CommandNames.Rewind] = LocalizationKeys.ResponseSeekTitle,
            [CommandNames.Restart] = LocalizationKeys.ResponseSeekTitle,
        };
    private static readonly IReadOnlyDictionary<string, (string Success, string Information)> ResultTitleKeys =
        new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            [CommandNames.Volume] = (LocalizationKeys.ResponseVolumeSuccessTitle, LocalizationKeys.ResponseVolumeInfoTitle),
            [CommandNames.Speed] = (LocalizationKeys.ResponseSpeedSuccessTitle, LocalizationKeys.ResponseSpeedInfoTitle),
            [CommandNames.Pitch] = (LocalizationKeys.ResponsePitchSuccessTitle, LocalizationKeys.ResponsePitchInfoTitle),
            [CommandNames.BassBoost] = (LocalizationKeys.ResponseBassBoostSuccessTitle, LocalizationKeys.ResponseBassBoostInfoTitle),
            [CommandNames.Filters] = (LocalizationKeys.ResponseFiltersSuccessTitle, LocalizationKeys.ResponseFiltersInfoTitle),
            [CommandNames.Karaoke] = (LocalizationKeys.ResponseKaraokeSuccessTitle, LocalizationKeys.ResponseKaraokeInfoTitle),
            [CommandNames.Remove] = (LocalizationKeys.ResponseRemoveSuccessTitle, LocalizationKeys.ResponseRemoveInfoTitle),
            [CommandNames.Move] = (LocalizationKeys.ResponseMoveSuccessTitle, LocalizationKeys.ResponseMoveInfoTitle),
            [CommandNames.SkipTo] = (LocalizationKeys.ResponseSkipToSuccessTitle, LocalizationKeys.ResponseSkipToInfoTitle),
            [CommandNames.Skip] = (LocalizationKeys.ResponseSkipSuccessTitle, LocalizationKeys.ResponseSkipInfoTitle),
            [CommandNames.Seek] = (LocalizationKeys.ResponseSeekSuccessTitle, LocalizationKeys.ResponseSeekInfoTitle),
            [CommandNames.Forward] = (LocalizationKeys.ResponseForwardSuccessTitle, LocalizationKeys.ResponseForwardInfoTitle),
            [CommandNames.Rewind] = (LocalizationKeys.ResponseRewindSuccessTitle, LocalizationKeys.ResponseRewindInfoTitle),
            [CommandNames.Restart] = (LocalizationKeys.ResponseRestartSuccessTitle, LocalizationKeys.ResponseRestartInfoTitle),
            [CommandNames.Autoplay] = (LocalizationKeys.ResponseAutoplaySuccessTitle, LocalizationKeys.ResponseAutoplayInfoTitle),
            [CommandNames.SearchPicker] = (LocalizationKeys.ResponseSearchPickerSuccessTitle, LocalizationKeys.ResponseSearchPickerInfoTitle),
            [CommandNames.Favorite] = (LocalizationKeys.ResponseFavoriteSuccessTitle, LocalizationKeys.ResponseFavoriteInfoTitle),
        };
    private static readonly IReadOnlyDictionary<string, string> OutcomeTitleKeys =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [LocalizationKeys.CreatePlaylistCommandUnknownError] = LocalizationKeys.ResponseHtmlCreatePlaylistCommandUnknownErrorTitle,
            [LocalizationKeys.ImportPlaylistCommandNoTracksFound] = LocalizationKeys.ResponseHtmlImportPlaylistCommandNoTracksFoundTitle,
            [LocalizationKeys.ImportPlaylistCommandUnknownError] = LocalizationKeys.ResponseHtmlImportPlaylistCommandUnknownErrorTitle,
            [LocalizationKeys.DeletePlaylistCommandDoesNotExist] = LocalizationKeys.ResponseHtmlDeletePlaylistCommandDoesNotExistTitle,
            [LocalizationKeys.DeletePlaylistCommandUnknownError] = LocalizationKeys.ResponseHtmlDeletePlaylistCommandUnknownErrorTitle,
            [LocalizationKeys.RenamePlaylistCommandPlaylistAlreadyExists] = LocalizationKeys.ResponseHtmlRenamePlaylistCommandPlaylistAlreadyExistsTitle,
            [LocalizationKeys.RenamePlaylistCommandUnknownError] = LocalizationKeys.ResponseHtmlRenamePlaylistCommandUnknownErrorTitle,
            [LocalizationKeys.LoadPlaylistCommandEmptyPlaylist] = LocalizationKeys.ResponseHtmlLoadPlaylistCommandEmptyPlaylistTitle,
            [LocalizationKeys.LoadPlaylistCommandUnknownError] = LocalizationKeys.ResponseHtmlLoadPlaylistCommandUnknownErrorTitle,
            [LocalizationKeys.ShuffleCommandNotEnoughTracks] = LocalizationKeys.ResponseHtmlShuffleCommandNotEnoughTracksTitle,
            [LocalizationKeys.LanguageCommandError] = LocalizationKeys.ResponseHtmlLanguageCommandErrorTitle,
            [LocalizationKeys.HistoryCommandEmpty] = LocalizationKeys.ResponseHtmlHistoryCommandEmptyTitle,
            [LocalizationKeys.PingCommandResponse] = LocalizationKeys.ResponseOutcomePingCommandResponseTitle,
            [LocalizationKeys.RepeatCommandRepeatingOn] = LocalizationKeys.ResponseOutcomeRepeatCommandRepeatingOnTitle,
            [LocalizationKeys.RepeatCommandRepeatingOff] = LocalizationKeys.ResponseOutcomeRepeatCommandRepeatingOffTitle,
            [LocalizationKeys.RepeatListCommandRepeatingOn] = LocalizationKeys.ResponseOutcomeRepeatListCommandRepeatingOnTitle,
            [LocalizationKeys.RepeatListCommandRepeatingOff] = LocalizationKeys.ResponseOutcomeRepeatListCommandRepeatingOffTitle,
            [LocalizationKeys.AddSongToPlaylistCommandAdded] = LocalizationKeys.ResponseOutcomeAddSongToPlaylistCommandAddedTitle,
            [LocalizationKeys.RemoveSongFromPlaylistCommandRemoved] = LocalizationKeys.ResponseOutcomeRemoveSongFromPlaylistCommandRemovedTitle,
            [LocalizationKeys.CreatePlaylistCommandAlreadyExists] = LocalizationKeys.ResponseOutcomeCreatePlaylistCommandAlreadyExistsTitle,
            [LocalizationKeys.ImportPlaylistCommandAlreadyExists] = LocalizationKeys.ResponseOutcomeImportPlaylistCommandAlreadyExistsTitle,
            [LocalizationKeys.LyricsUnavailable] = LocalizationKeys.ResponseOutcomeLyricsUnavailableTitle,
            [LocalizationKeys.RecommendationsUnavailable] = LocalizationKeys.ResponseOutcomeRecommendationsUnavailableTitle,
            [LocalizationKeys.PreviousCommandError] = LocalizationKeys.ResponseOutcomePreviousCommandErrorTitle,
            [LocalizationKeys.ResumeCommandError] = LocalizationKeys.ResponseOutcomeResumeCommandErrorTitle,
            [LocalizationKeys.SeekCommandInvalid] = LocalizationKeys.ResponseOutcomeSeekCommandInvalidTitle,
            [LocalizationKeys.QueueCommandInvalid] = LocalizationKeys.ResponseOutcomeQueueCommandInvalidTitle,
            [LocalizationKeys.FiltersCommandInvalid] = LocalizationKeys.ResponseOutcomeFiltersCommandInvalidTitle,
            [LocalizationKeys.FiltersCommandOperationFailed] = LocalizationKeys.ResponseOutcomeFiltersCommandOperationFailedTitle,
            [LocalizationKeys.FilterPresetMissing] = LocalizationKeys.ResponseOutcomeFilterPresetMissingTitle,
            [LocalizationKeys.FavoriteMissing] = LocalizationKeys.ResponseOutcomeFavoriteMissingTitle,
            [LocalizationKeys.LanguageCommandInvalidLanguage] = LocalizationKeys.ResponseOutcomeLanguageCommandInvalidLanguageTitle,
        };

    /// <summary>Resolves a localized result title without changing the command's severity or execution state.</summary>
    public string GetResponseTitleKey(IDiscordMessage message, string localizationKey, string fallbackTitleKey)
    {
        if (localizationKey != LocalizationKeys.PlaybackCommandResponse)
        {
            return GetStatusTitleKey(localizationKey, fallbackTitleKey);
        }

        var command = (message.Content ?? string.Empty).Split((char[]?)null, CommandTokenCount, StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault() ?? string.Empty;
        var prefix = botSettings?.Value.Prefix ?? DefaultCommandPrefix;

        if (command.StartsWith(prefix, StringComparison.Ordinal))
        {
            command = command[prefix.Length..];
        }

        if (ResultTitleKeys.TryGetValue(command, out var titles))
        {
            if (fallbackTitleKey == LocalizationKeys.ResponseSuccessTitle)
            {
                return titles.Success;
            }

            if (fallbackTitleKey == LocalizationKeys.ResponseUsageTitle)
            {
                return titles.Information;
            }
        }

        return CommandTitleKeys.TryGetValue(command, out var titleKey) ? titleKey : fallbackTitleKey;
    }

    /// <summary>Selects result-specific titles using stable localization keys rather than translated text.</summary>
    public static string GetStatusTitleKey(string key, string fallbackTitleKey)
    {
        if (OutcomeTitleKeys.TryGetValue(key, out var title))
        {
            return title;
        }

        return key switch
        {
            LocalizationKeys.SeekCommandOutsideTrack => LocalizationKeys.ResponseInvalidPositionTitle,
            LocalizationKeys.SeekCommandUnsupported => LocalizationKeys.ResponseSeekUnsupportedTitle,
            LocalizationKeys.VolumeCommandInvalid => LocalizationKeys.ResponseInvalidVolumeTitle,
            LocalizationKeys.FiltersParameterInvalid or LocalizationKeys.FiltersAdvancedInvalid
                or LocalizationKeys.BassBoostCommandInvalid => LocalizationKeys.ResponseInvalidEffectsTitle,
            LocalizationKeys.QueueCommandChanged => LocalizationKeys.ResponseQueueChangedTitle,
            LocalizationKeys.LyricsUnavailable or LocalizationKeys.RecommendationsUnavailable => LocalizationKeys.ResponseProviderTitle,
            LocalizationKeys.MusicConfigForbidden or LocalizationKeys.FilterPresetForbidden => LocalizationKeys.ResponsePermissionTitle,
            LocalizationKeys.HelpCommandUnknown => LocalizationKeys.ResponseUnknownCommandTitle,
            ValidationErrorKeys.UserNotInVoiceChannel => LocalizationKeys.ResponseVoiceRequiredTitle,
            ValidationErrorKeys.BotIsNotConnectedError or ValidationErrorKeys.LavalinkError => LocalizationKeys.ResponsePlaybackUnavailableTitle,
            ValidationErrorKeys.QueueCapacityExceeded => LocalizationKeys.ResponseQueueFullTitle,
            ValidationErrorKeys.PlaybackOutcomeUnknown or ValidationErrorKeys.PlaybackStatePending
                or ValidationErrorKeys.PlaybackBusy => LocalizationKeys.ResponsePlaybackPendingTitle,
            LocalizationKeys.PlaybackWrongVoiceChannel => LocalizationKeys.ResponseSameVoiceTitle,
            LocalizationKeys.NowPlayingCommandNoTrack or LocalizationKeys.SkipCommandError
                or LocalizationKeys.PauseCommandError => LocalizationKeys.ResponseNoTrackTitle,
            LocalizationKeys.ListPlaylistsCommandNoPlaylists => LocalizationKeys.PlaylistDesignNoneTitle,
            LocalizationKeys.ViewPlaylistCommandEmptyPlaylist => LocalizationKeys.PlaylistDesignEmptyTitle,
            LocalizationKeys.FavoriteEmpty => LocalizationKeys.FavoriteDesignEmptyTitle,
            LocalizationKeys.ViewPlaylistCommandPlaylistDoesNotExist => LocalizationKeys.PlaylistDesignMissingTitle,
            LocalizationKeys.ListPlaylistsCommandUnknownError or LocalizationKeys.ViewPlaylistCommandUnknownError
                => LocalizationKeys.PlaylistDesignErrorTitle,
            LocalizationKeys.QueueCommandEmpty => LocalizationKeys.ResponseQueueEmptyTitle,
            LocalizationKeys.TwentyFourSevenCommandEnabled => LocalizationKeys.ResponseAlwaysOnEnabledTitle,
            LocalizationKeys.TwentyFourSevenCommandDisabled => LocalizationKeys.ResponseAlwaysOnDisabledTitle,
            LocalizationKeys.MusicEmptyLeave => LocalizationKeys.ResponsePlaybackClearedTitle,
            LocalizationKeys.ClearCommandResponse => LocalizationKeys.ResponseQueueClearedTitle,
            LocalizationKeys.ShuffleCommandResponse => LocalizationKeys.ResponseShuffleTitle,
            LocalizationKeys.PauseCommandResponse => LocalizationKeys.ResponsePauseTitle,
            LocalizationKeys.ResumeCommandResponse => LocalizationKeys.ResponseResumeTitle,
            LocalizationKeys.PreviousCommandResponse => LocalizationKeys.ResponsePreviousTitle,
            LocalizationKeys.RepeatCommandRepeatingOn or LocalizationKeys.RepeatCommandRepeatingOff
                or LocalizationKeys.RepeatListCommandRepeatingOn or LocalizationKeys.RepeatListCommandRepeatingOff => LocalizationKeys.ResponseRepeatTitle,
            LocalizationKeys.SearchPickerWaiting => LocalizationKeys.ResponseSearchPickerTitle,
            LocalizationKeys.CreatePlaylistCommandCreated => LocalizationKeys.ResponsePlaylistCreatedTitle,
            LocalizationKeys.ImportPlaylistCommandSaved => LocalizationKeys.ResponsePlaylistSavedTitle,
            LocalizationKeys.DeletePlaylistCommandDeleted => LocalizationKeys.ResponsePlaylistDeletedTitle,
            LocalizationKeys.RenamePlaylistCommandRenamed => LocalizationKeys.ResponsePlaylistRenamedTitle,
            LocalizationKeys.AddSongToPlaylistCommandAdded or LocalizationKeys.RemoveSongFromPlaylistCommandRemoved => LocalizationKeys.ResponsePlaylistUpdatedTitle,
            LocalizationKeys.LoadPlaylistCommandLoaded => LocalizationKeys.ResponsePlaylistLoadedTitle,
            LocalizationKeys.LanguageCommandResponse => LocalizationKeys.ResponseLanguageTitle,
            _ => fallbackTitleKey
        };
    }
}
