using DC_bot.Repositories.Discovery;
using DC_bot.Startup.DependencyInjection;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Infrastructure.Clients;
using MelodiasMario.Discovery.Core.Search.UseCases;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DC_bot_tests.UnitTests.Startup;

[Trait("Category", "Unit")]
public sealed class DiscoveryRegistrationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RemoteContentHasNoLegacyFavoriteWriter(bool mobileApi)
    {
        var configuration = RemoteConfiguration();
        configuration["DiscoveryContent:RemoteEnabled"] = "true";
        var services = new ServiceCollection().AddDiscoveryContent(configuration, mobileApi);
        using var provider = services.BuildServiceProvider();

        Assert.IsType<TrackDiscoveryClient>(provider.GetRequiredService<IDiscoveryClient>());
        Assert.Null(provider.GetService<IFavoriteRepository>());
        Assert.Null(provider.GetService<LavalinkSearchClient>());
    }

    [Fact]
    public void RemotePickerDoesNotRegisterLegacyStorage()
    {
        var services = new ServiceCollection().AddSearchPicker(RemoteConfiguration());
        using var provider = services.BuildServiceProvider();

        Assert.IsType<DiscoveryServiceClient>(provider.GetRequiredService<ISearchPickerClient>());
        Assert.Null(provider.GetService<ISearchSettingsRepository>());
    }

    [Fact]
    public async Task DefaultSearchStaysLocalWithoutDiscoveryCredentials()
    {
        var services = new ServiceCollection().AddSearchOptions(new ConfigurationBuilder().Build()).AddSearchProvider();
        await using var provider = services.BuildServiceProvider();
        var search = provider.GetRequiredService<GetMusicSearchCapabilitiesUseCase>();

        Assert.All(await search.ExecuteAsync(default), capability => Assert.False(capability.SupportsTrackSearch));
        Assert.IsType<LavalinkMusicSearchProvider>(provider.GetRequiredService<IMusicSearchProvider>());
    }

    private static IConfiguration RemoteConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DiscoverySearch:RemoteEnabled"] = "true",
            ["DiscoveryPicker:RemoteEnabled"] = "true",
            ["InternalClients:discovery:BaseAddress"] = "https://discovery.invalid",
            ["InternalClients:discovery:Key"] = Convert.ToBase64String(Enumerable.Range(1, 32).Select(value => (byte)value).ToArray())
        }).Build();
}
