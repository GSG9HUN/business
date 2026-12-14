using MelodiasMario.InternalHttp.Hosting;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Playlists.Api.Security;

public static class InternalRequestAuthentication
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        InternalAuthentication.Register(
            services,
            configuration,
            "playlists",
            "mobile-gateway",
            "playback-mobile",
            "playback");
    }

    public static void Map(WebApplication app)
    {
        InternalProbeEndpoints.Map(app);
    }
}
