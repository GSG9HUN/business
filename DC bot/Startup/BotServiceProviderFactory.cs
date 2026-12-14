using DC_bot.Configuration;
using DC_bot.DependencyInjection;
using DC_bot.Repositories.Discovery;
using DC_bot.Repositories.Playback;
using DC_bot.Repositories.Playlists.Remote;
using DC_bot.Startup.DependencyInjection;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Infrastructure.Discord;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DC_bot.Startup;

/// <summary>
/// Builds the provider from runtime settings and domain registration extensions.
/// </summary>
internal static class BotServiceProviderFactory
{

    /// <summary>
    /// Constructs the adapter or runtime object from supplied context and dependencies.
    /// </summary>
    /// <param name="settings">The settings supplied for this operation.</param>
    /// <returns>The value produced for the supplied operation context.</returns>
    public static ServiceProvider Create(BotRuntimeSettings settings)
    {
        return Create(settings.BotSettings, settings.LavalinkSettings, settings.PostgresConnectionString);
    }

    /// <summary>
    /// Constructs the adapter or runtime object from supplied context and dependencies.
    /// </summary>
    /// <param name="botSettings">The bot settings supplied for this operation.</param>
    /// <param name="lavalinkSettings">The lavalink settings supplied for this operation.</param>
    /// <param name="postgresConnectionString">The postgres connection string supplied for this operation.</param>
    /// <returns>The value produced for the supplied operation context.</returns>
    public static ServiceProvider Create(
        BotSettings botSettings,
        LavalinkSettings lavalinkSettings,
        string? postgresConnectionString = null)
    {
        return Register(botSettings, lavalinkSettings,
            postgresConnectionString ?? BotConfigurationLoader.BuildPostgresConnectionString()).BuildServiceProvider();
    }

    internal static IServiceCollection Register(BotSettings botSettings, LavalinkSettings lavalinkSettings, string postgresConnectionString)
    {
        var discordToken = botSettings.Token ?? throw new Exception("DISCORD_TOKEN is not set.");
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        return new ServiceCollection().AddBotLogging()
            .AddCoreBotServices(botSettings, configuration)
            .AddSingleton<IGuildSettingsAccess>(provider => new DiscordGuildSettingsClient(
                provider.GetRequiredService<IHttpClientFactory>().CreateClient("GuildSettings"), discordToken))
            .AddDiscordRuntime(discordToken)
            .AddLavalinkRuntime(lavalinkSettings, localDiscovery: !configuration.GetValue<bool>("DiscoveryOwner:RemoteEnabled")
                && !configuration.GetValue<bool>("DiscoveryContent:RemoteEnabled"))
            .AddPersistenceServices(postgresConnectionString)
            .ConfigurePlaylistOwner(configuration, mobileApi: false)
            .AddSearchPicker(configuration)
            .AddDiscoveryContent(configuration, mobileApi: false)
            .AddCommandServices()
            .AddSingleton<IPlaybackView, PlaybackView<DC_bot.Db.BotDbContext>>()
            .AddSingleton<GetGuildSettingsUseCase>()
            .AddMusicServices()
            .AddCompatibilityPlaylists();
    }
}
