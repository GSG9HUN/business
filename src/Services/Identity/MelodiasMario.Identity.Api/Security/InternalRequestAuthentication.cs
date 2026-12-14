using MelodiasMario.InternalHttp.Hosting;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api.Security;

public static class InternalRequestAuthentication
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        InternalAuthentication.Register(
            services,
            configuration,
            "identity",
            "mobile-gateway",
            "playback",
            "playlists",
            "discovery");
    }

    public static void Map(WebApplication app)
    {
        InternalProbeEndpoints.Map(app);
    }
}
