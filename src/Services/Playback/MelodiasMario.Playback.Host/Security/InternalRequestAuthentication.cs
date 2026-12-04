using MelodiasMario.InternalHttp.Hosting;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Playback.Host.Security;

public static class InternalRequestAuthentication
{
    public static bool Register(IServiceCollection services, IConfiguration configuration)
    {
        return InternalAuthentication.Register(
            services,
            configuration,
            "playback",
            "mobile-gateway");
    }

    public static void Map(WebApplication app)
    {
        InternalProbeEndpoints.Map(app);
    }
}
