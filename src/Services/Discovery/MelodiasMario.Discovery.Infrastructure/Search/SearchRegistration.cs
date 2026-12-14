using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Discovery.Infrastructure.Search;

/// <summary>Registers the Discovery search adapter and its isolated REST client.</summary>
public static class SearchRegistration
{
    public static IServiceCollection AddSearchOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MusicSearchOptions>()
            .Bind(configuration.GetSection("MusicSearch"))
            .Validate(o => o.TimeoutSeconds is >= 1 and <= 30 && o.MaxResults is >= 1 and <= 20, "Music search timeout must be 1-30 seconds and MaxResults 1-20.")
            .Validate(o => Uri.TryCreate(o.BaseAddress, UriKind.Absolute, out var uri)
            && uri.Scheme is "http" or "https"
            && string.IsNullOrEmpty(uri.UserInfo), "Music search requires an HTTP(S) Lavalink base address.")
            .ValidateOnStart();
        return services;
    }

    public static IServiceCollection AddSearchProvider(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddTransient<IMusicSearchProvider, LavalinkMusicSearchProvider>();
        services.AddTransient<GetMusicSearchCapabilitiesUseCase>();
        services.AddTransient<SearchMusicUseCase>();
        services.AddSingleton<MusicSearchQuota>();
        return services.AddLavalinkReader();
    }

    public static IServiceCollection AddLavalinkReader(this IServiceCollection services)
    {
        services.AddHttpClient<LavalinkSearchClient>((provider, client) =>
        {
            client.BaseAddress = new Uri(provider.GetRequiredService<IOptions<MusicSearchOptions>>().Value.BaseAddress.TrimEnd('/') + "/");
            client.Timeout = Timeout.InfiniteTimeSpan;
        })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, MaxConnectionsPerServer = 8 })
            .RemoveAllLoggers();
        return services;
    }
}
