using MelodiasMario.Identity.Contracts.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

/// <summary>Maps identity routes to their handlers and filters.</summary>
public static class IdentityEndpoints
{
    /// <summary>
    /// Maps playback guild, authentication, profile and guild access operations.
    /// </summary>
    /// <param name="app">The web application to map the endpoints to.</param>
    public static void MapIdentityEndpoints(this WebApplication app)
    {
        app.MapPlaybackGuildEndpoints();
        app.MapGuildMembershipEndpoints();

        var ownerRoutes = app.MapGroup(IdentityRoutes.Root)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(IdentityFilters.RequireGatewayAsync);

        var serviceRoutes = ownerRoutes.MapGroup("")
            .AddEndpointFilter(IdentityFilters.RequireServiceAsync);
        var userRoutes = ownerRoutes.MapGroup("")
            .AddEndpointFilter(IdentityFilters.RequireUserAsync);
        var guildRoutes = ownerRoutes.MapGroup("")
            .AddEndpointFilter(IdentityFilters.RequireGuildAsync);

        serviceRoutes.MapPost(IdentityRoutes.RequesterNames, IdentityHandlers.RequesterNamesAsync);
        serviceRoutes.MapPost(IdentityRoutes.Start, IdentityHandlers.StartAsync);
        serviceRoutes.MapPost(IdentityRoutes.GuildRevisions, IdentityHandlers.GuildRevisionsAsync);
        serviceRoutes.MapPost(IdentityRoutes.Callback, IdentityHandlers.CallbackAsync);
        serviceRoutes.MapPost(IdentityRoutes.Exchange, IdentityHandlers.ExchangeAsync);
        serviceRoutes.MapPost(IdentityRoutes.Refresh, IdentityHandlers.RefreshAsync);
        serviceRoutes.MapPost(IdentityRoutes.Logout, IdentityHandlers.LogoutAsync);

        userRoutes.MapPost(IdentityRoutes.CurrentUser, IdentityHandlers.CurrentUserAsync);
        userRoutes.MapPost(IdentityRoutes.Profile, IdentityHandlers.ProfileAsync);
        userRoutes.MapPost(IdentityRoutes.Settings, IdentityHandlers.SettingsAsync);
        userRoutes.MapPost(IdentityRoutes.Guilds, IdentityHandlers.GuildsAsync);

        guildRoutes.MapPost(IdentityRoutes.GuildDetail, IdentityHandlers.GuildDetailAsync);
        guildRoutes.MapPost(IdentityRoutes.GuildAccess, IdentityHandlers.GuildAccessAsync);
    }
}
