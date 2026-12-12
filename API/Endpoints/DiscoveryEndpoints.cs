using API.Handlers.Discovery;
using API.Validation;
using MelodiasMario.MobileGateway.Features.Discovery;

namespace API.Endpoints;

public static class DiscoveryEndpoints
{
    public static RouteGroupBuilder MapDiscoveryEndpoints(this RouteGroupBuilder group) =>
        group.MapDiscoveryRoutes<GuildIdValidationFilter>(DiscoveryHandlers.ReadAsync, DiscoveryHandlers.SaveAsync, DiscoveryHandlers.RemoveAsync);
}
