using System.Net;
using DC_bot.BotControl;
using DC_bot.DependencyInjection;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using DC_bot.Repositories.Playlists.Remote;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

// Run only against the isolated fixture. There is deliberately no reachable legacy store.
using var api = Host(true);
using var bot = Host(false);
var ct = CancellationToken.None;
var catalog = api.GetRequiredService<IPlaylistRepository>();
var tracks = bot.GetRequiredService<IPlaylistTrackRepository>();
var target = new PlaylistMutationTarget(456, 8);
var track = new PlaylistTrackInput("Queue", "remote", "https://example.org/song");

if (args is ["outage"])
{
    using var scope = PlaylistDelegation.MobileRequest(42, 456);
    await Unavailable(() => bot.GetRequiredService<IPlaylistClient>().ReadAsync(new PlaylistSelection(456, 42, 8, null), ct));
    await Unavailable(() => tracks.CheckImportAsync(456, "Offline", "offline", ct));
    Console.WriteLine("Remote Load and Import failed closed with the owner stopped.");
    return;
}

using (PlaylistDelegation.MobileRequest(42))
{
    var metadata = await api.GetRequiredService<GetPlaylistMetadataUseCase>().ExecuteAsync(8, ct);
    Check(metadata?.GuildId == 456);
    Check(await catalog.SetArtworkAsync(target, "https://example.org/art", ct));
    var saved = await api.GetRequiredService<IPlaylistClient>().CreateAsync(new QueueSnapshot(456, 42, "route-save",
        "Route queue", [new CapturedTrack(1, "remote", track.TrackUri)]), ct);
    Check(saved.PlaylistId > 0);
}

using (PlaylistDelegation.MobileRequest(42, 456))
{
    Check(await tracks.CheckAppendAsync(target, "route-add", ct) is null);
    Check((await tracks.AppendAsync(target, track, "route-add", ct)).Status == TrackChangeStatus.Added);
    Check((await tracks.CheckAppendAsync(target, "route-add", ct))?.SavedCount == 1);
    Check((await catalog.GetTracksAsync(8, ct)).Single().TrackIdentifier == "remote");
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
    var playlists = bot.GetRequiredService<IPlaylistRepository>();
    var created = await playlists.CreateEmptyAsync(123, "A & B", ct);
    var item = await playlists.GetByGuildAndNameAsync(123, "A & B", ct);
    Check(item is not null && item.Id == created.PlaylistId);
    Check(await playlists.DeleteAsync(new PlaylistMutationTarget(123, item!.Id, item.Name), ct));
}

async Task DeniedMobile()
{
    using var scope = PlaylistDelegation.MobileRequest(43, 123);

    try
    {
        await tracks.CheckImportAsync(123, "Forbidden", "denied", ct);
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
        ["PlaylistOwner:RemoteEnabled"] = "true",
        ["InternalClients:AllowInsecureHttp"] = "true",
        ["InternalClients:playlists:BaseAddress"] = origin,
        ["InternalClients:mobile-playlists:BaseAddress"] = origin,
        ["InternalClients:playlists:Key"] = Environment.GetEnvironmentVariable(mobile ? "PLAYLIST_MOBILE_KEY" : "PLAYLIST_PLAYBACK_KEY"),
        ["InternalClients:mobile-playlists:Key"] = Environment.GetEnvironmentVariable("PLAYLIST_QUEUED_KEY")
    }).Build();
    var services = new ServiceCollection().AddPersistenceServices("Host=unreachable.invalid;Database=legacy")
        .ConfigurePlaylistOwner(config, mobile).BuildServiceProvider();
    Check(services.GetRequiredService<IPlaylistRepository>() is not DC_bot.Repositories.Playlists.PlaylistRepository);
    Check(services.GetRequiredService<IPlaylistTrackRepository>() is not DC_bot.Repositories.Playlists.PlaylistTrackWriter);
    Check(services.GetServices<IPlaylistRepository>().Count() == 1);
    Check(services.GetServices<IPlaylistTrackRepository>().Count() == 1);
    Check(services.GetService<IPlaylistSnapshotRepository>() is null);
    return services;
}

static void Check(bool success)
{
    if (!success)
    {
        throw new InvalidOperationException("Playlist routing assertion failed.");
    }
}
