using DC_bot.Configuration;
using DC_bot.Interface.Service.Music.PlaylistServiceInterface;
using DC_bot.Repositories.Playlists.Remote;
using DC_bot.Service.Localization;
using DC_bot.Service.Music.PlaylistService;
using DC_bot.Startup.DependencyInjection;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playback.Host.Owner;
using MelodiasMario.Playback.Infrastructure.Clients;
using MelodiasMario.Playback.Infrastructure.Discord;

namespace DC_bot.Startup;

internal static class OwnerRuntimeRegistration
{
    internal static IServiceCollection Register(BotSettings bot, LavalinkSettings node, string connection, IConfiguration configuration)
    {
        var token = bot.Token ?? throw new InvalidOperationException("Missing Discord token.");
        return new ServiceCollection()
            .AddBotLogging()
            .AddPlaybackIdentityClient(configuration)
            .AddSingleton<IdentityLanguageClient>()
            .AddDiscordRuntimeServices(bot, identityOwnerEnabled: true)
            .AddSingleton<IGuildSettingsAccess>(provider => new DiscordGuildSettingsClient(
                provider.GetRequiredService<IHttpClientFactory>().CreateClient("GuildSettings"), token))
            .AddDiscordRuntime(token)
            .AddPlaybackVoice(node)
            .AddPlaybackStorage(connection)
            .AddPlaylistOwnerClient(configuration, mobileApi: false)
            .AddSingleton<LoadPlaylistUseCase>()
            .AddSingleton<PlaylistCatalogClient>()
            .AddSingleton<OwnerTrackProvider>()
            .AddSingleton<OwnerPlaylistService>()
            .AddSingleton<IPlaylistService>(provider => provider.GetRequiredService<OwnerPlaylistService>())
            .AddSingleton<IQueuedPlaylistWriter>(provider => provider.GetRequiredService<OwnerPlaylistService>())
            .AddRemotePicker(configuration)
            .AddRemoteContent(configuration, mobileApi: false)
            .AddCommandServices()
            .AddSingleton<GetGuildSettingsUseCase>()
            .AddMusicServices(configuration);
    }
}
