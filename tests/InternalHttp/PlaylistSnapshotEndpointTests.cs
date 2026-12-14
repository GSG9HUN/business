using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playback.Infrastructure.Clients;
using MelodiasMario.Playlists.Api;
using MelodiasMario.Playlists.Api.Security;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class PlaylistSnapshotEndpointTests
{
    private static readonly byte[] Key = Enumerable.Range(1, 32).Select(value => (byte)value).ToArray();
    private static readonly byte[] QueuedKey = Enumerable.Range(65, 32).Select(value => (byte)value).ToArray();
    private static readonly byte[] GatewayKey = Enumerable.Range(33, 32).Select(value => (byte)value).ToArray();

    [Fact]
    public async Task SignedRoundTripRetriesLostResponseWithIdenticalSnapshotAndReadsById()
    {
        var repository = new SnapshotRepository();
        await using var app = await StartAsync(repository);
        using var transport = app.GetTestClient();
        var calls = 0;
        using var client = new HttpClient(new StubHttpMessageHandler(async (request, ct) =>
        {
            using var copy = new HttpRequestMessage(request.Method, request.RequestUri);
            copy.Headers.Authorization = request.Headers.Authorization;

            if (request.Content is not null)
            {
                copy.Content = new StringContent(await request.Content.ReadAsStringAsync(ct),
                    System.Text.Encoding.UTF8, "application/json");
            }

            var response = await transport.SendAsync(copy, ct);

            if (++calls == 1)
            {
                response.EnsureSuccessStatusCode();
                response.Dispose();
                throw new TaskCanceledException("Lost response after commit.");
            }

            return response;
        }));
        var settings = InternalClientSettings.Read(app.Configuration, "playback", "playlists");
        var playlistClient = new PlaylistServiceClient(client, settings);
        var snapshot = new QueueSnapshot(123, 42, "key", " Mix ", [new(7, "encoded", "https://example.org/song")]);
        var saved = await playlistClient.CreateAsync(snapshot, CancellationToken.None);

        Assert.Equal(17L, saved.PlaylistId);
        Assert.Equal(2, repository.Writes.Count);
        Assert.Equal(repository.Writes[0], repository.Writes[1]);
        var loadPlaylistUseCase = new LoadPlaylistUseCase(playlistClient);
        var playlist = await loadPlaylistUseCase.ExecuteAsync(new(123, 42, 17, null), CancellationToken.None);
        Assert.Equal("encoded", Assert.Single(playlist!.Tracks).TrackIdentifier);
        Assert.Null(await loadPlaylistUseCase.ExecuteAsync(new(456, 42, 17, null), CancellationToken.None));
    }

    [Theory]
    [InlineData("playback-mobile", 456)]
    [InlineData("mobile-gateway", 123)]
    [InlineData("playback", 456)]
    public async Task WrongCallerOrGuildCannotRead(string caller, int guild)
    {
        var repository = new SnapshotRepository();
        await using var app = await StartAsync(repository);
        using var client = app.GetTestClient();
        var token = InternalTokenIssuer.Create(caller, "playlists", caller == "playback" ? Key : caller == "playback-mobile" ? QueuedKey : GatewayKey,
            new InternalActor(42, (ulong)guild));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.GetAsync("/internal/v1/guilds/123/playlist-snapshots?playlistId=17");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, repository.Reads);
    }

    [Fact]
    public async Task OnlyAuthorizedSubscribersCanReadQueuedSnapshots()
    {
        var repository = new SnapshotRepository();
        await using var app = await StartAsync(repository);
        using var client = app.GetTestClient();
        const string path = "/internal/v1/guilds/123/playlist-snapshots";

        using var anonymous = await client.GetAsync(path + "?playlistId=17");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        using var anonymousWrite = await client.PostAsJsonAsync(path, new
        {
        });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousWrite.StatusCode);
        var token = InternalTokenIssuer.Create("playback-mobile", "playlists", QueuedKey, new InternalActor(42, 123));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var read = await client.GetAsync(path + "?playlistId=17");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(1, repository.Reads);
        Assert.Empty(repository.Writes);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task QueuedReadRequiresCurrentMembershipAndPremium(bool member, bool premium)
    {
        var repository = new SnapshotRepository();
        await using var app = await StartAsync(repository, member, premium);
        using var client = app.GetTestClient();
        var token = InternalTokenIssuer.Create("playback-mobile", "playlists", QueuedKey, new InternalActor(42, 123));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var read = await client.GetAsync("/internal/v1/guilds/123/playlist-snapshots?playlistId=17");
        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal(0, repository.Reads);
    }

    private static async Task<WebApplication> StartAsync(SnapshotRepository repository, bool member = true, bool premium = true)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalAuth:Enabled"] = "true",
            ["InternalAuth:Callers:playback"] = Convert.ToBase64String(Key),
            ["InternalAuth:Callers:playback-mobile"] = Convert.ToBase64String(QueuedKey),
            ["InternalAuth:Callers:mobile-gateway"] = Convert.ToBase64String(GatewayKey),
            ["InternalClients:identity:Key"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
            ["InternalClients:identity:BaseAddress"] = "https://identity.invalid",
            ["ConnectionStrings:Playlists"] = "Host=unused.invalid;Database=playlist_db;Username=playlist_runtime",
            ["PlaylistOwner:AdmissionSeconds"] = "5",
            ["PlaylistOptions:MaxPlaylistsPerGuild"] = "5",
            ["PlaylistOptions:MaxTracksPerPlaylist"] = "100",
            ["PlaylistOptions:MaxImportedTracks"] = "100",
            ["InternalClients:playlists:BaseAddress"] = "https://localhost",
            ["InternalClients:playlists:Key"] = Convert.ToBase64String(Key)
        });
        InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
        builder.Services.AddPlaylistWriterHost(builder.Configuration);
        builder.Services.AddHttpClient("playlist-identity").ConfigurePrimaryHttpMessageHandler(() =>
            new StubHttpMessageHandler((request, _) =>
            {
                var guild = ulong.Parse(request.RequestUri!.Segments[^2].TrimEnd('/'));
                return Task.FromResult(new HttpResponseMessage
                {
                    Content = JsonContent.Create(new PlaylistAccessReply(guild, 42, premium, member, DateTimeOffset.UtcNow, null))
                });
            }));
        builder.Services.AddSingleton<IPlaylistSnapshotReader>(repository);
        builder.Services.AddSingleton<IPlaylistSnapshotRepository>(repository);
        var app = builder.Build();
        InternalRequestAuthentication.Map(app);
        app.MapPlaylistWriter();
        await app.StartAsync();
        return app;
    }

    private sealed class SnapshotRepository : IPlaylistSnapshotRepository
    {
        public List<(string RequestId, string Fingerprint)> Writes { get; } = [];
        public int Reads
        {
            get; private set;
        }

        public Task<SnapshotResult> CreateAsync(PlaylistSnapshot snapshot, string fingerprint, CancellationToken cancellationToken)
        {
            Assert.Equal(42UL, snapshot.UserId);
            Assert.Equal(123UL, snapshot.GuildId);
            Assert.Equal("Mix", snapshot.Name);
            Writes.Add((snapshot.RequestId, fingerprint));
            return Task.FromResult(new SnapshotResult(17, null));
        }

        public Task<StoredPlaylist?> ReadAsync(ulong guildId, long? playlistId, string? name, CancellationToken cancellationToken)
        {
            Reads++;
            return Task.FromResult<StoredPlaylist?>(guildId == 123 && playlistId == 17
                ? new StoredPlaylist(123, 17, "Mix", [new(1, 17, 1, "Queue", "encoded", "https://example.org/song")])
                : null);
        }
    }
}
