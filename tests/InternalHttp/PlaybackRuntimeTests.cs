using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Errors;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Hosting;
using MelodiasMario.Playback.Host.Hosting.Configuration;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.PlaylistServiceInterface;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.PlaylistServiceInterface.Models;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Localization;
using MelodiasMario.Playback.Host.Runtime.Music.PlaylistService;
using MelodiasMario.Playback.Infrastructure.Clients;
using MelodiasMario.Playback.Infrastructure.Clients.Playlists;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playlists.Contracts.Catalog;
using MelodiasMario.Playlists.Contracts.ReadModels;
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
        var modules = typeof(DiscordRuntime).Assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && type.Name.EndsWith("SlashCommand", StringComparison.Ordinal))
            .ToArray();
        Assert.Equal(41, modules.Length);
        Assert.All(modules, type => Assert.IsType(type, provider.GetRequiredService(type)));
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

    [Fact]
    public async Task GuildLanguageChangesOnlyAfterIdentityAcknowledgesTheWrite()
    {
        var requests = new List<string>();
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            requests.Add(request.RequestUri!.AbsolutePath);
            var caller = new JwtSecurityTokenHandler().ReadJwtToken(request.Headers.Authorization!.Parameter);
            Assert.Equal("playback", caller.Issuer);
            if (request.Method == HttpMethod.Post)
            {
                return Task.FromResult(new HttpResponseMessage { Content = JsonContent.Create(new { value = "hu" }) });
            }

            Assert.Equal(HttpMethod.Put, request.Method);
            Assert.Equal("42", caller.Payload["actor_id"].ToString());
            Assert.Equal("123", caller.Payload["guild_id"].ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        });

        await using var provider = CreateRuntime(Configuration(), identityHandler: handler);
        var identity = provider.GetRequiredService<IdentityLanguageClient>();
        var localization = provider.GetRequiredService<LocalizationService>();
        var defaultText = localization.Get(LocalizationKeys.PingCommandDescription);
        await identity.LoadAsync(123, default);
        var translated = localization.Get(123, LocalizationKeys.PingCommandDescription);
        Assert.NotEqual(defaultText, translated);
        await Assert.ThrowsAsync<LocalizationException>(() => identity.SaveAsync(123, 42, "en", default));
        Assert.Equal(translated, localization.Get(123, LocalizationKeys.PingCommandDescription));
        Assert.Equal(defaultText, localization.Get(456, LocalizationKeys.PingCommandDescription));
        Assert.Equal(["/internal/v1/identity/playback/123/available", "/internal/v1/identity/playback/123/language"], requests);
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

    [Fact]
    public async Task DiscordRenameAndMobileReplayUseSeparateActorsAndNeverRetryTheWrite()
    {
        var requests = new List<(string Issuer, string Actor, string Guild, string Method, string Path)>();
        var handler = new StubHttpMessageHandler(async (message, ct) =>
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(message.Headers.Authorization!.Parameter);
            var path = message.RequestUri!.PathAndQuery;
            requests.Add((jwt.Issuer, jwt.Payload["actor_id"].ToString()!, jwt.Payload["guild_id"].ToString()!, message.Method.Method, path));
            if (path.EndsWith("/metadata?name=Old", StringComparison.Ordinal))
            {
                return new HttpResponseMessage { Content = JsonContent.Create(new PlaylistMetadata(7, 123, "Old", null)) };
            }
            if (message.Method == HttpMethod.Put)
            {
                var rename = await message.Content!.ReadFromJsonAsync<RenamePlaylistRequest>(ct);
                Assert.Equal(new RenamePlaylistRequest("New", "Old"), rename);
                return new HttpResponseMessage { Content = JsonContent.Create(new PlaylistWriteReply("Updated")) };
            }
            return new HttpResponseMessage { Content = JsonContent.Create(new PlaylistWriteReply("Added")) };
        });

        await using var provider = CreateRuntime(Configuration(), handler);
        var playlists = provider.GetRequiredService<IPlaylistService>();
        using (PlaylistDelegation.Discord(42, 123))
        {
            Assert.Equal(RenamePlaylistResult.Renamed, await playlists.RenamePlaylistAsync(123, "Old", " New ", default));
            Assert.Equal(ListPlaylistsStatus.UnknownError, (await playlists.ListPlaylistsAsync(999, default)).Status);
            using (PlaylistDelegation.MobileRequest(91, 123))
            {
                var writer = provider.GetRequiredService<IQueuedPlaylistWriter>();
                Assert.Equal(AddSongResult.Added, await writer.AddTrackAsync(123, 7, "track", "replay", default));
            }
        }
        Assert.Equal(ListPlaylistsStatus.UnknownError, (await playlists.ListPlaylistsAsync(123, default)).Status);
        const string prefix = "/internal/v1/guilds/123/playlists";
        Assert.Equal(new[]
        {
            ("playback", "42", "123", "GET", prefix + "/metadata?name=Old"),
            ("playback", "42", "123", "PUT", prefix + "/7/name"),
            ("playback-mobile", "91", "123", "GET", prefix + "/7/append-check?commandId=replay")
        }, requests);
    }

    [Fact]
    public async Task ForeignPlaylistIsRejectedAndCallerCancellationPropagates()
    {
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage
        {
            Content = JsonContent.Create(new[] { new PlaylistSummary(7, 999, "Foreign", 1, null) })
        }));
        await using var provider = CreateRuntime(Configuration(), handler);
        using var delegation = PlaylistDelegation.Discord(42, 123);
        var playlists = provider.GetRequiredService<IPlaylistService>();
        var result = await playlists.ListPlaylistsAsync(123, default);
        Assert.Equal(ListPlaylistsStatus.UnknownError, result.Status);
        Assert.Empty(result.Playlists);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => playlists.ListPlaylistsAsync(123, new CancellationToken(true)));
    }

    private static ServiceProvider CreateRuntime(IConfiguration config, HttpMessageHandler? handler = null,
        HttpMessageHandler? identityHandler = null)
    {
        var services =
        OwnerRuntimeRegistration.Register(new BotSettings { Token = "test-only", Prefix = "!" },
            new LavalinkSettings { Hostname = "node.invalid", Password = "test-only" },
            "Host=unused.invalid;Database=playback_db;Username=playback_runtime", config)
            .AddSingleton(Moq.Mock.Of<DSharpPlus.Clients.IShardOrchestrator>());
        if (handler is not null)
        {
            services.AddHttpClient("playlist-owner").ConfigurePrimaryHttpMessageHandler(() => handler);
        }
        if (identityHandler is not null)
        {
            services.AddHttpClient(IdentityClientRegistration.ClientName).ConfigurePrimaryHttpMessageHandler(() => identityHandler);
        }
        return services.BuildServiceProvider();
    }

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
