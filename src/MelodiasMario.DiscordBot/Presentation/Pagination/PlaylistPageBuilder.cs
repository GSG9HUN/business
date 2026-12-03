using MelodiasMario.Constants;
using MelodiasMario.Helper;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Interface.Service.Music.PlaylistServiceInterface.Models;
using MelodiasMario.Interface.Service.Presentation.Models;
using MelodiasMario.Service.Presentation;

namespace MelodiasMario.Presentation.Pagination;

/// <summary>Formats saved-playlist rows without owning or replacing pagination sessions.</summary>
/// <param name="localization">Resolves the playlist title and row text.</param>
public sealed class PlaylistPageBuilder(ILocalizationService localization)
{
    /// <summary>Builds localized saved-playlist pages preserving persisted row order.</summary>
    public PaginationRequest BuildPlaylistPages(ulong guildId, ViewPlaylistResult result)
    {
        var title = localization.Get(
            guildId,
            LocalizationKeys.PlaylistDesignTitle,
            DiscordTextSanitizer.EscapeMentions(result.PlaylistName.Trim())
        );
        var rows = result.Tracks.Select(track => localization.Get(
            guildId,
            LocalizationKeys.ViewPlaylistCommandTrack,
            track.OrderNumber,
            DiscordTextSanitizer.EscapeMentions(track.Title)
        ))
            .ToArray();
        return DiscordPaginationService.FromItems(title, rows);
    }
}
