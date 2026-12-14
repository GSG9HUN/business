using MelodiasMario.MobileGateway.Features.Discovery;
using MelodiasMario.MobileGateway.Handlers.Discovery;
using MelodiasMario.MobileGateway.Public.Validation;

namespace MelodiasMario.MobileGateway.Public.Endpoints;

public static class DiscoveryEndpoints
{
    public static RouteGroupBuilder MapDiscoveryEndpoints(this RouteGroupBuilder group) =>
        group.MapDiscoveryRoutes<GuildIdValidationFilter>(DiscoveryHandlers.ReadAsync, DiscoveryHandlers.SaveAsync, DiscoveryHandlers.RemoveAsync);
}
