using MelodiasMario.MobileGateway.Features.Search;
using MelodiasMario.MobileGateway.Public.Validation;
using MusicSearchHandlers = MelodiasMario.MobileGateway.Handlers.MusicSearch.MusicSearchHandlers;

namespace MelodiasMario.MobileGateway.Public.Endpoints;

public static class MusicSearchEndpoints
{
    public static RouteGroupBuilder MapMusicSearchEndpoints(this RouteGroupBuilder group) =>
        group.MapMusicSearchRoutes<GuildIdValidationFilter>(MusicSearchHandlers.GetCapabilitiesAsync, MusicSearchHandlers.SearchAsync);
}
