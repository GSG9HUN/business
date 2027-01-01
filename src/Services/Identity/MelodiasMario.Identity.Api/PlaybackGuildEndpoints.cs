using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

/// <summary>Maps playback guild routes to their handlers and filters.</summary>
internal static class PlaybackGuildEndpoints
{
    private const string EntitlementsRoute = "/internal/v1/identity/playback/entitlements";
    private const string GuildRoute = "/internal/v1/identity/playback/{guildId}";
    private const string AvailableRoute = "/available";
    private const string PremiumRoute = "/premium";
    private const string LanguageRoute = "/language";

    /// <summary>Enforces delegation scope before invoking guild workflows.</summary>
    internal static void MapPlaybackGuildEndpoints(this WebApplication app)
    {
        app.MapGet(EntitlementsRoute, PlaybackGuildHandlers.EntitlementsAsync)
            .RequireAuthorization(InternalAuthentication.Policy);

        var routes = app.MapGroup(GuildRoute)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(PlaybackGuildFilters.RequirePlaybackAsync);

        // Only the Discord host observes guild availability. Bootstrapping grants no premium rights.
        routes.MapPost(AvailableRoute, PlaybackGuildHandlers.AvailableAsync);
        routes.MapGet(PremiumRoute, PlaybackGuildHandlers.PremiumAsync);
        routes.MapPut(LanguageRoute, PlaybackGuildHandlers.LanguageAsync);
    }
}
