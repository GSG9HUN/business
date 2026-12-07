using MelodiasMario.InternalHttp.Hosting;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api.Security;

public static class InternalRequestAuthentication
{
    public static bool Register(IServiceCollection services, IConfiguration configuration)
    {
        return InternalAuthentication.Register(
            services,
            configuration,
            "identity",
            "mobile-gateway",
            "legacy-projection",
            "playback",
            "playlists",
            "discovery");
    }

    public static void Map(WebApplication app)
    {
        InternalProbeEndpoints.Map(app);
    }
}
