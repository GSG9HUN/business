using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Common.Presentation.Models;

namespace MelodiasMario.Playback.Host.Discord.Features.Playlists.Presentation;

internal sealed class PlaylistsPresenter(ILocalizationService localization)
{
    internal static void RegisterTitles()
    {
        ResponseTitles.Outcome(LocalizationKeys.CreatePlaylistCommandUnknownError, LocalizationKeys.ResponseHtmlCreatePlaylistCommandUnknownErrorTitle);
        ResponseTitles.Outcome(LocalizationKeys.ImportPlaylistCommandNoTracksFound, LocalizationKeys.ResponseHtmlImportPlaylistCommandNoTracksFoundTitle);
        ResponseTitles.Outcome(LocalizationKeys.ImportPlaylistCommandUnknownError, LocalizationKeys.ResponseHtmlImportPlaylistCommandUnknownErrorTitle);
        ResponseTitles.Outcome(LocalizationKeys.DeletePlaylistCommandDoesNotExist, LocalizationKeys.ResponseHtmlDeletePlaylistCommandDoesNotExistTitle);
        ResponseTitles.Outcome(LocalizationKeys.DeletePlaylistCommandUnknownError, LocalizationKeys.ResponseHtmlDeletePlaylistCommandUnknownErrorTitle);
        ResponseTitles.Outcome(LocalizationKeys.RenamePlaylistCommandPlaylistAlreadyExists, LocalizationKeys.ResponseHtmlRenamePlaylistCommandPlaylistAlreadyExistsTitle);
        ResponseTitles.Outcome(LocalizationKeys.RenamePlaylistCommandUnknownError, LocalizationKeys.ResponseHtmlRenamePlaylistCommandUnknownErrorTitle);
        ResponseTitles.Outcome(LocalizationKeys.LoadPlaylistCommandEmptyPlaylist, LocalizationKeys.ResponseHtmlLoadPlaylistCommandEmptyPlaylistTitle);
        ResponseTitles.Outcome(LocalizationKeys.LoadPlaylistCommandUnknownError, LocalizationKeys.ResponseHtmlLoadPlaylistCommandUnknownErrorTitle);
        ResponseTitles.Outcome(LocalizationKeys.AddSongToPlaylistCommandAdded, LocalizationKeys.ResponseOutcomeAddSongToPlaylistCommandAddedTitle);
        ResponseTitles.Outcome(LocalizationKeys.RemoveSongFromPlaylistCommandRemoved, LocalizationKeys.ResponseOutcomeRemoveSongFromPlaylistCommandRemovedTitle);
        ResponseTitles.Outcome(LocalizationKeys.CreatePlaylistCommandAlreadyExists, LocalizationKeys.ResponseOutcomeCreatePlaylistCommandAlreadyExistsTitle);
        ResponseTitles.Outcome(LocalizationKeys.ImportPlaylistCommandAlreadyExists, LocalizationKeys.ResponseOutcomeImportPlaylistCommandAlreadyExistsTitle);
        ResponseTitles.Outcome(LocalizationKeys.ListPlaylistsCommandNoPlaylists, LocalizationKeys.PlaylistDesignNoneTitle);
        ResponseTitles.Outcome(LocalizationKeys.ViewPlaylistCommandEmptyPlaylist, LocalizationKeys.PlaylistDesignEmptyTitle);
        ResponseTitles.Outcome(LocalizationKeys.ViewPlaylistCommandPlaylistDoesNotExist, LocalizationKeys.PlaylistDesignMissingTitle);
        ResponseTitles.Outcome(LocalizationKeys.ListPlaylistsCommandUnknownError, LocalizationKeys.PlaylistDesignErrorTitle);
        ResponseTitles.Outcome(LocalizationKeys.ViewPlaylistCommandUnknownError, LocalizationKeys.PlaylistDesignErrorTitle);
        ResponseTitles.Outcome(LocalizationKeys.CreatePlaylistCommandCreated, LocalizationKeys.ResponsePlaylistCreatedTitle);
        ResponseTitles.Outcome(LocalizationKeys.ImportPlaylistCommandSaved, LocalizationKeys.ResponsePlaylistSavedTitle);
        ResponseTitles.Outcome(LocalizationKeys.DeletePlaylistCommandDeleted, LocalizationKeys.ResponsePlaylistDeletedTitle);
        ResponseTitles.Outcome(LocalizationKeys.RenamePlaylistCommandRenamed, LocalizationKeys.ResponsePlaylistRenamedTitle);
        ResponseTitles.Outcome(LocalizationKeys.LoadPlaylistCommandLoaded, LocalizationKeys.ResponsePlaylistLoadedTitle);
    }

    public PaginationRequest BuildPlaylistPages(ulong guildId, ViewPlaylistResult result)
    {
        var title = localization.Get(guildId, LocalizationKeys.PlaylistDesignTitle,
            DiscordTextSanitizer.EscapeMentions(result.PlaylistName.Trim()));
        var rows = result.Tracks.Select(track => localization.Get(guildId,
                LocalizationKeys.ViewPlaylistCommandTrack, track.OrderNumber,
                DiscordTextSanitizer.EscapeMentions(track.Title)))
            .ToArray();
        return DiscordPaginationService.FromItems(title, rows);
    }
}
