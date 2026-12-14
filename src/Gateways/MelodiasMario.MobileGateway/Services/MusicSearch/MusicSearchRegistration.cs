using System.Threading.RateLimiting;
using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Services.MusicSearch;

public static class MusicSearchRegistration
{
    public static IServiceCollection AddMusicSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MusicSearchOptions>(configuration.GetSection("MusicSearch"));
        var settings = InternalClientSettings.Read(configuration, "mobile-gateway", "discovery");
        services.AddHttpContextAccessor();
        services.AddHttpClient("discovery-search", client => client.Timeout = TimeSpan.FromSeconds(65))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
            .RemoveAllLoggers();
        services.AddScoped<IMusicSearchService>(provider => new RemoteMusicSearchProvider(
            provider.GetRequiredService<IHttpContextAccessor>(), provider.GetRequiredService<IHttpClientFactory>(), settings));
        services.AddRateLimiter(options =>
        {
            options.AddPolicy("music-search", context => RateLimitPartition.GetFixedWindowLimiter(context.User.FindFirst("sub")?.Value ?? "anonymous", _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await context.HttpContext.Response.WriteAsJsonAsync(new MusicSearchErrorResponse("SearchRateLimited", "Too many search requests. Retry later."), token);
            };
        });
        return services;
    }
}
