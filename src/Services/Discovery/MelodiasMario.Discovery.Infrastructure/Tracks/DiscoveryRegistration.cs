using MelodiasMario.Discovery.Core.Favorites.UseCases;
using MelodiasMario.Discovery.Core.Lyrics;
using MelodiasMario.Discovery.Core.Lyrics.UseCases;
using MelodiasMario.Discovery.Core.Recommendations;
using MelodiasMario.Discovery.Core.Recommendations.UseCases;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Discovery.Infrastructure.Tracks;

public static class DiscoveryRegistration
{
    public static IServiceCollection AddFavoriteOperations(this IServiceCollection services) =>
        services.AddSingleton<GetFavoritesUseCase>().AddSingleton<SaveFavoriteUseCase>()
            .AddSingleton<RemoveFavoriteUseCase>().AddSingleton<FavoriteUseCase>();

    public static IServiceCollection AddTrackProviders(this IServiceCollection services) =>
        services.AddTransient<ILyricsProvider, LavalinkDiscoveryProvider>()
            .AddTransient<IPlaybackTrackProvider, LavalinkDiscoveryProvider>()
            .AddTransient<LoadPlaybackTracksUseCase>()
            .AddTransient<IRecommendationProvider, LavalinkDiscoveryProvider>()
            .AddTransient<GetLyricsUseCase>().AddTransient<GetRecommendationsUseCase>();
}
