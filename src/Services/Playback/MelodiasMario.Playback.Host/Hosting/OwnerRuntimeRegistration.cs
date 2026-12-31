using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playback.Host.Discord.Features.Guilds.Membership;
using MelodiasMario.Playback.Host.Hosting.Configuration;
using MelodiasMario.Playback.Host.Hosting.DependencyInjection;
using MelodiasMario.Playback.Host.Owner;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.PlaylistServiceInterface;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Localization;
using MelodiasMario.Playback.Host.Runtime.Music.PlaylistService;
using MelodiasMario.Playback.Infrastructure.Clients;
using MelodiasMario.Playback.Infrastructure.Clients.Playlists;
using MelodiasMario.Playback.Infrastructure.Discord;

namespace MelodiasMario.Playback.Host.Hosting;

internal static class OwnerRuntimeRegistration
{
    internal static IServiceCollection Register(BotSettings bot, LavalinkSettings node, string connection, IConfiguration configuration)
    {
        var token = bot.Token ?? throw new InvalidOperationException("Missing Discord token.");
        return new ServiceCollection()
            .AddBotLogging()
            .AddPlaybackIdentityClient(configuration)
            .AddSingleton<IdentityLanguageClient>()
            .AddSingleton<IdentityMembershipClient>()
            .AddSingleton<GuildMembershipWorker>()
            .AddDiscordRuntimeServices(bot)
            .AddSingleton<IGuildSettingsAccess>(provider => new DiscordGuildSettingsClient(
                provider.GetRequiredService<IHttpClientFactory>().CreateClient("GuildSettings"), token))
            .AddDiscordRuntime(token)
            .AddPlaybackVoice(node)
            .AddPlaybackStorage(connection)
            .AddPlaylistOwnerClient(configuration)
            .AddSingleton<LoadPlaylistUseCase>()
            .AddSingleton<PlaylistCatalogClient>()
            .AddSingleton<OwnerTrackProvider>()
            .AddSingleton<OwnerPlaylistService>()
            .AddSingleton<IPlaylistService>(provider => provider.GetRequiredService<OwnerPlaylistService>())
            .AddSingleton<IQueuedPlaylistWriter>(provider => provider.GetRequiredService<OwnerPlaylistService>())
            .AddRemotePicker(configuration)
            .AddRemoteContent(configuration)
            .AddCommandServices()
            .AddSingleton<GetGuildSettingsUseCase>()
            .AddMusicServices(configuration);
    }
}
