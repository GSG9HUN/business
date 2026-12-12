using API.Validation;
using MelodiasMario.MobileGateway.Features.Search;
using MusicSearchHandlers = API.Handlers.MusicSearch.MusicSearchHandlers;

namespace API.Endpoints;

public static class MusicSearchEndpoints
{
    public static RouteGroupBuilder MapMusicSearchEndpoints(this RouteGroupBuilder group) =>
        group.MapMusicSearchRoutes<GuildIdValidationFilter>(MusicSearchHandlers.GetCapabilitiesAsync, MusicSearchHandlers.SearchAsync);
}
