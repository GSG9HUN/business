using MelodiasMario.InternalHttp.Hosting;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Discovery.Api.Security;

public static class InternalRequestAuthentication
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        InternalAuthentication.Register(
            services,
            configuration,
            "discovery",
            "mobile-gateway",
            "playback");
    }

    public static void Map(WebApplication app)
    {
        InternalProbeEndpoints.Map(app);
    }
}
