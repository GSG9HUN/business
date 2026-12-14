using MelodiasMario.Playback.Host.Hosting;
using MelodiasMario.Playback.Host.Owner;

var builder = WebApplication.CreateBuilder(args);
await PlaybackOwnerHost.RunAsync(
    builder, connection => new DiscordRuntime(connection, builder.Configuration), CancellationToken.None);
