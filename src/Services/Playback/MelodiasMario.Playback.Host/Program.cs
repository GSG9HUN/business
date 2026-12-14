using MelodiasMario.Playback.Host.Owner;

var builder = WebApplication.CreateBuilder(args);
await PlaybackOwnerHost.RunAsync(
    builder, connection => new DC_bot.Startup.DiscordRuntime(connection, builder.Configuration), CancellationToken.None);
