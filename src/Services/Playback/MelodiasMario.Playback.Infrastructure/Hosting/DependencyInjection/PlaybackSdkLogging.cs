namespace MelodiasMario.Playback.Host.Hosting.DependencyInjection;

/// <summary>Sets the log levels for the Discord and Lavalink clients.</summary>
internal static class PlaybackSdkLogging
{
    private const string DiscordCategory = "DSharpPlus";
    private const string LavalinkCategory = "Lavalink4NET";

    /// <summary>Keeps SDK diagnostics independent of the host category names.</summary>
    internal static ILoggingBuilder AddPlaybackSdkFilters(this ILoggingBuilder builder) =>
        builder.AddFilter(DiscordCategory, LogLevel.Debug)
            .AddFilter(LavalinkCategory, LogLevel.Debug);
}
