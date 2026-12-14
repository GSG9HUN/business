using System.Net.Http.Json;
using System.Security.Cryptography;
using DC_bot.Interface.Service.Persistence.GuildBotStatus;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Host.Owner;
using MelodiasMario.Playlists.Api;
using MelodiasMario.Playlists.Core.Playlists;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;
using GuildAccessStatus = MelodiasMario.MobileGateway.Clients.Models.GuildAccessStatus;
using PlaybackAuth = MelodiasMario.Playback.Host.Security.InternalRequestAuthentication;
using PlaylistsAuth = MelodiasMario.Playlists.Api.Security.InternalRequestAuthentication;

namespace MelodiasMario.InternalHttp.IntegrationTests;

/// <summary>Runs the signed owner routes with strict storage doubles and a simulated Identity service.</summary>
internal sealed class PlaylistQueueFixture
{
    // Lavalink v3 captures with the same URL, distinct covers and durations of 10 and 20 seconds.
    internal const string TrackUrl = "https://youtu.be/id";
    internal const string FirstTrack = "QAAAYAMABFNvbmcABkF1dGhvcgAAAAAAACcQAAJpZAABABNodHRwczovL3lvdXR1LmJlL2lkAQAZaHR0cHM6Ly9pbWcuaW52YWxpZC9maXJzdAAAB3lvdXR1YmUAAAAAAAAAAA==";
    internal const string LaterTrack = "QAAAYAMABFNvbmcABkF1dGhvcgAAAAAAAE4gAAJpZAABABNodHRwczovL3lvdXR1LmJlL2lkAQAZaHR0cHM6Ly9pbWcuaW52YWxpZC9sYXRlcgAAB3lvdXR1YmUAAAAAAAAAAA==";

    internal Mock<IQueueView> Queue { get; } = new(MockBehavior.Strict);
    internal Mock<IPlaylistRepository> Catalog { get; } = new(MockBehavior.Strict);
    internal Mock<IGuildPlaylistTracks> Tracks { get; } = new(MockBehavior.Strict);
    internal Mock<IPlaylistSnapshotRepository> Snapshots { get; } = new(MockBehavior.Strict);
    internal List<ulong[]> NameLookups { get; } = [];
    internal Dictionary<ulong, string> Names { get; } = [];
    internal GuildAccessStatus GatewayAccess { get; init; } = GuildAccessStatus.Allowed;
    internal bool OwnerMembership { get; init; } = true;
    internal bool OwnerPremium { get; init; } = true;

    internal static QueueItemRecord Row(int id, string? requester = null, ulong guildId = 123) =>
        new(id, guildId, id, FirstTrack, null, null, requester, QueueItemState.Queued, null, null,
            DateTimeOffset.UtcNow, null, null);

    internal HttpResponseMessage Identity(HttpRequestMessage request)
    {
        if (request.RequestUri!.AbsolutePath == "/internal/v1/identity/requester-names")
        {
            var lookup = request.Content!.ReadFromJsonAsync<RequesterNamesRequest>().GetAwaiter().GetResult()!;
            NameLookups.Add(lookup.UserIds);
            return Reply(new
            {
                value = Names.Where(pair => lookup.UserIds.Contains(pair.Key)).ToDictionary()
            });
        }

        Assert.Equal("/internal/v1/identity/guilds/access", request.RequestUri.AbsolutePath);
        return Reply(new
        {
            value = GatewayAccess
        });
    }

    internal async Task<WebApplication> StartPlaybackAsync()
    {
        var builder = OwnerBuilder();
        Assert.True(PlaybackAuth.Register(builder.Services, builder.Configuration));
        builder.Services.AddSingleton(Queue.Object);
        builder.Services.AddSingleton(Mock.Of<IPlaybackView>(MockBehavior.Strict));
        builder.Services.AddSingleton(Mock.Of<IGuildSettingsReader>(MockBehavior.Strict));
        builder.Services.AddSingleton(Mock.Of<IGuildStatusReader>(MockBehavior.Strict));
        var app = builder.Build();
        PlaybackViewEndpoints.Map(app);
        await app.StartAsync();
        return app;
    }

    internal async Task<WebApplication> StartPlaylistsAsync()
    {
        var builder = OwnerBuilder();
        var config = builder.Configuration;
        config["InternalClients:identity:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        config["InternalClients:identity:BaseAddress"] = "https://identity.invalid";
        config["ConnectionStrings:Playlists"] = "Host=unused.invalid;Database=playlist_db;Username=playlist_runtime";
        config["PlaylistOwner:AdmissionSeconds"] = "5";
        config["InternalAuth:Callers:playback"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        config["InternalAuth:Callers:playback-mobile"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        config["PlaylistOptions:MaxPlaylistsPerGuild"] = "5";
        config["PlaylistOptions:MaxTracksPerPlaylist"] = "100";
        config["PlaylistOptions:MaxImportedTracks"] = "100";
        Assert.True(PlaylistsAuth.Register(builder.Services, config));
        builder.Services.AddPlaylistWriterHost(config);
        builder.Services.AddSingleton(Catalog.Object);
        builder.Services.AddSingleton(Tracks.Object);
        builder.Services.AddSingleton(Snapshots.Object);
        builder.Services.AddHttpClient("playlist-identity").ConfigurePrimaryHttpMessageHandler(() =>
            new StubHttpMessageHandler((request, _) =>
            {
                Assert.Equal("/internal/v1/identity/playlists/123/access", request.RequestUri!.AbsolutePath);
                return Task.FromResult(Reply(new PlaylistAccessReply(
                    123, 42, OwnerPremium, OwnerMembership, DateTimeOffset.UtcNow, null)));
            }));
        var app = builder.Build();
        app.MapPlaylistWriter();
        await app.StartAsync();
        return app;
    }

    private static WebApplicationBuilder OwnerBuilder()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration["InternalAuth:Enabled"] = "true";
        builder.Configuration["InternalAuth:Callers:mobile-gateway"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        return builder;
    }
}
