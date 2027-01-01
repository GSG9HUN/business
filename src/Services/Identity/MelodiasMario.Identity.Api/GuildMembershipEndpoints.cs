using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

/// <summary>Maps guild membership routes to their handlers and filters.</summary>
internal static class GuildMembershipEndpoints
{
    private const string MembershipsRoute = "/internal/v1/identity/playback/memberships";
    private const string BeginRoute = "/{guildId}/begin";
    private const string GenerationRoute = "/{guildId}/{generation}";

    /// <summary>Maps installation generations and roster writes to their HTTP outcomes.</summary>
    internal static void MapGuildMembershipEndpoints(this WebApplication app)
    {
        var routes = app.MapGroup(MembershipsRoute)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(GuildMembershipFilters.RequirePlaybackAsync);

        routes.MapGet("/", GuildMembershipHandlers.ActiveGuildsAsync);
        routes.MapPost(BeginRoute, GuildMembershipHandlers.BeginAsync);
        routes.MapPut(GenerationRoute, GuildMembershipHandlers.ReplaceAsync);
        routes.MapDelete(GenerationRoute, GuildMembershipHandlers.RemoveAsync);
    }
}
