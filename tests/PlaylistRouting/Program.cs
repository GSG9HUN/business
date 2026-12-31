using System.Net;
using System.Security.Claims;
using MelodiasMario.MobileGateway.Clients;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Contracts.Owner.V1;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Infrastructure.Clients.Playlists;
using MelodiasMario.Playlists.Contracts.Catalog;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using var api = Host(true);
using var bot = Host(false);
var ct = CancellationToken.None;
var gateway = api.GetRequiredService<PlaylistClient>();
var catalog = bot.GetRequiredService<PlaylistCatalogClient>();
var track = new EncodedTrack("Queue", "remote", "https://example.org/song");

if (args is ["outage"])
{
    using var scope = PlaylistDelegation.MobileRequest(42, 456);
    await Unavailable(() => bot.GetRequiredService<IPlaylistClient>().ReadAsync(new PlaylistSelection(456, 42, 8, null), ct));
    await Unavailable(() => catalog.CheckImportAsync(456, "Offline", "offline", ct));
    Console.WriteLine("Remote Load and Import failed closed with the owner stopped.");
    return;
}

var metadata = await gateway.MetadataAsync(8, ct);
Check(metadata?.GuildId == 456);
var artwork = new ArtworkRequest("https://example.org/art", metadata!.Name);
Check(await gateway.MutateAsync(metadata, HttpMethod.Put, "/artwork", artwork, ct) == "Updated");
var saved = await gateway.SaveAsync(456, "route-save", "Route queue", [new CapturedItem(1, "remote", track.Url)], ct);
Check(saved.PlaylistId > 0);

using (PlaylistDelegation.MobileRequest(42, 456))
{
    Check(await catalog.CheckAppendAsync(456, 8, null, "route-add", ct) is null);
    var append = new AppendRequest("route-add", null, track);
    Check((await catalog.AppendAsync(456, 8, append, ct)).Status == "Added");
    Check((await catalog.CheckAppendAsync(456, 8, null, "route-add", ct))?.SavedCount == 1);
    Check((await gateway.TracksAsync(456, [8], ct)).Single().TrackIdentifier == "remote");
    var loaded = await bot.GetRequiredService<IPlaylistClient>().ReadAsync(new PlaylistSelection(456, 42, 8, null), ct);
    Check(loaded?.Tracks.Single().TrackIdentifier == "remote");
}

var recovery = bot.GetRequiredService<IPlaylistCommandRecovery>();
var interrupted = new BotControlCommandRecord("route-add", 456, 42, BotControlCommandTypes.AddSong,
    BotControlCommandState.Started, null, null, DateTimeOffset.UtcNow, null, null, null);
Check(await recovery.SettleAsync(interrupted, ct));
Check(!await recovery.SettleAsync(interrupted with { CommandId = "route-missing" }, ct));

await Task.WhenAll(Discord(), DeniedMobile());
Console.WriteLine("API metadata, artwork, queue save, queued append/replay, load and concurrent Discord/mobile isolation passed.");

async Task Discord()
{
    using var scope = PlaylistDelegation.Discord(43, 123);
    var created = await catalog.CreateAsync(123, "A & B", ct);
    var item = await catalog.FindAsync(123, "A & B", ct);
    Check(item is not null && item.Id == created.PlaylistId);
    Check(await catalog.DeleteAsync(123, item!.Name, ct) == "Updated");
}

async Task DeniedMobile()
{
    using var scope = PlaylistDelegation.MobileRequest(43, 123);

    try
    {
        await catalog.CheckImportAsync(123, "Forbidden", "denied", ct);
        throw new InvalidOperationException("Queued mobile request inherited Discord privileges.");
    }
    catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Forbidden)
    {
        // Expected for a non-member.
    }
}

static async Task Unavailable(Func<Task> action)
{
    try
    {
        await action();
        throw new InvalidOperationException("The unavailable owner was bypassed.");
    }
    catch (HttpRequestException exception) when (exception.StatusCode is null)
    {
        // No fallback to a legacy store.
    }
}

static ServiceProvider Host(bool mobile)
{
    var origin = Environment.GetEnvironmentVariable("OWNER_URL") ?? "http://playlist-writer:8080";
    var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["InternalClients:AllowInsecureHttp"] = "true",
        ["InternalClients:playlists:BaseAddress"] = origin,
        ["InternalClients:mobile-playlists:BaseAddress"] = origin,
        ["InternalClients:playlists:Key"] = Environment.GetEnvironmentVariable(mobile ? "PLAYLIST_MOBILE_KEY" : "PLAYLIST_PLAYBACK_KEY"),
        ["InternalClients:mobile-playlists:Key"] = Environment.GetEnvironmentVariable("PLAYLIST_QUEUED_KEY")
    }).Build();
    var services = new ServiceCollection();
    if (mobile)
    {
        services.AddSingleton<IConfiguration>(config);
        services.AddHttpClient("playlists");
        services.AddHttpContextAccessor();
        services.AddSingleton<PlaylistClient>();
        var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "42")], "fixture"))
        };
        return provider;
    }

    return services.AddPlaylistOwnerClient(config)
        .AddSingleton<PlaylistCatalogClient>()
        .BuildServiceProvider();
}

static void Check(bool success)
{
    if (!success)
    {
        throw new InvalidOperationException("Playlist routing assertion failed.");
    }
}
