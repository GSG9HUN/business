using System.Reflection;
using System.Security.Cryptography;
using DC_bot.Configuration;
using DC_bot.Constants;
using DC_bot.Interface;
using DC_bot.Interface.Service.BotControl;
using DC_bot.Interface.Service.Music.PlaylistServiceInterface;
using DC_bot.Service.Music.PlaylistService;
using DC_bot.Startup;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Infrastructure.Clients;
using MelodiasMario.Playback.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class PlaybackRuntimeTests
{
    [Fact]
    public async Task IsolatedHostResolvesAllCommandsAndOnlyOwnerClientsWithoutLoggingIn()
    {
        var config = Configuration();
        await using var provider = CreateRuntime(config);
        var expected = typeof(CommandNames).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral).Select(field => (string)field.GetRawConstantValue()!).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(50, expected.Length);
        Assert.Equal(expected, provider.GetServices<ICommand>().Select(command => command.Name).Order(StringComparer.Ordinal));
        Assert.IsType<IdentityPremiumClient>(provider.GetRequiredService<IGuildPremiumAccess>());
        Assert.IsType<DiscoveryServiceClient>(provider.GetRequiredService<ISearchPickerClient>());
        Assert.IsType<TrackDiscoveryClient>(provider.GetRequiredService<IDiscoveryClient>());
        Assert.IsType<OwnerPlaylistService>(provider.GetRequiredService<IPlaylistService>());
        Assert.Same(provider.GetRequiredService<IPlaylistService>(), provider.GetRequiredService<IQueuedPlaylistWriter>());
        Assert.NotNull(provider.GetRequiredService<IBotControlWorker>());
        Assert.NotNull(provider.GetRequiredService<IDbContextFactory<PlaybackDbContext>>());
        Assert.DoesNotContain(typeof(DiscordRuntime).Assembly.GetReferencedAssemblies(),
            reference => reference.Name is "DC bot.Persistence" or "API" or "MelodiasMario");
    }

    [Theory]
    [InlineData("identity")]
    [InlineData("discovery")]
    [InlineData("playlists")]
    [InlineData("mobile-playlists")]
    public void MissingOwnerCredentialCannotFallBackToSharedStorage(string owner)
    {
        var config = Configuration();
        config[$"InternalClients:{owner}:Key"] = null;
        Assert.Throws<InvalidOperationException>(() => CreateRuntime(config));
    }

    private static ServiceProvider CreateRuntime(IConfiguration config) =>
        OwnerRuntimeRegistration.Register(new BotSettings { Token = "test-only", Prefix = "!" },
            new LavalinkSettings { Hostname = "node.invalid", Password = "test-only" },
            "Host=unused.invalid;Database=playback_db;Username=playback_runtime", config)
            .AddSingleton(Moq.Mock.Of<DSharpPlus.Clients.IShardOrchestrator>())
            .BuildServiceProvider();

    private static IConfiguration Configuration()
    {
        var config = new ConfigurationManager();
        foreach (var owner in new[] { "identity", "discovery", "playlists", "mobile-playlists" })
        {
            var service = owner == "mobile-playlists" ? "playlists" : owner;
            config[$"InternalClients:{owner}:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            config[$"InternalClients:{owner}:BaseAddress"] = $"https://{service}.invalid";
        }
        config["MUSIC_JOIN_DEADLINE"] = "00:00:30";
        config["MUSIC_LEAVE_DEADLINE"] = "00:00:15";
        return config;
    }
}
