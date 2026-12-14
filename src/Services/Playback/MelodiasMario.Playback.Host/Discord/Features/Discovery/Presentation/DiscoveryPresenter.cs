using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Features.Discovery.Presentation;

internal static class DiscoveryPresenter
{
    internal static void RegisterTitles()
    {
        ResponseTitles.Command(CommandNames.SearchPicker, LocalizationKeys.ResponseSearchPickerTitle, LocalizationKeys.ResponseSearchPickerSuccessTitle, LocalizationKeys.ResponseSearchPickerInfoTitle);
        ResponseTitles.Command(CommandNames.Autoplay, LocalizationKeys.ResponseAutoplayTitle, LocalizationKeys.ResponseAutoplaySuccessTitle, LocalizationKeys.ResponseAutoplayInfoTitle);
        ResponseTitles.Command(CommandNames.Lyrics, LocalizationKeys.ResponseLyricsTitle);
        ResponseTitles.Command(CommandNames.Favorite, LocalizationKeys.ResponseFavoritesTitle, LocalizationKeys.ResponseFavoriteSuccessTitle, LocalizationKeys.ResponseFavoriteInfoTitle);
        ResponseTitles.Command(CommandNames.Recommendations, LocalizationKeys.ResponseRecommendationsTitle);
        ResponseTitles.Outcome(LocalizationKeys.LyricsUnavailable, LocalizationKeys.ResponseOutcomeLyricsUnavailableTitle);
        ResponseTitles.Outcome(LocalizationKeys.RecommendationsUnavailable, LocalizationKeys.ResponseOutcomeRecommendationsUnavailableTitle);
        ResponseTitles.Outcome(LocalizationKeys.FavoriteMissing, LocalizationKeys.ResponseOutcomeFavoriteMissingTitle);
        ResponseTitles.Outcome(LocalizationKeys.FavoriteEmpty, LocalizationKeys.FavoriteDesignEmptyTitle);
        ResponseTitles.Outcome(LocalizationKeys.SearchPickerWaiting, LocalizationKeys.ResponseSearchPickerTitle);
    }
}
