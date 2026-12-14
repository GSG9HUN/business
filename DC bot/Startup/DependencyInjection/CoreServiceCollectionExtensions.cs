using DC_bot.Configuration;
using DC_bot.Interface.Service.BotControl;
using DC_bot.Interface.Service.Music;
using DC_bot.Service;
using DC_bot.Service.BotControl;
using DC_bot.Service.Localization;
using DC_bot.Wrapper.Discord;
using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Core.Language.UseCases;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Host.Hosting.DependencyInjection;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DC_bot.Startup.DependencyInjection;

/// <summary>
/// Registers the core runtime dependencies at the composition root.
/// </summary>
public static class CoreServiceCollectionExtensions
{

    /// <summary>
    /// Registers the core bot services dependencies with the shared service collection.
    /// </summary>
    /// <param name="services">The services supplied for this operation.</param>
    /// <param name="botSettings">The bot settings supplied for this operation.</param>
    /// <param name="configuration">The same configuration used by the bot composition root.</param>
    /// <returns>The service collection with these registrations, allowing further composition.</returns>
    public static IServiceCollection AddCoreBotServices(
        this IServiceCollection services, BotSettings botSettings, IConfiguration configuration)
    {
        var identityOwnerEnabled = configuration.GetValue<bool>("IdentityOwner:Enabled");

        if (identityOwnerEnabled)
        {
            services.AddPlaybackIdentityClient(configuration);
            services.AddSingleton<IdentityLanguageClient>();
        }
        else
        {
            services.AddSingleton<IGuildPremiumAccess, GuildPremiumAccess>();
        }

        return services.AddDiscordPresentation(botSettings, identityOwnerEnabled)
            .AddSingleton<DiscordClientEventHandler>()
            .AddSingleton<BotService>()
            .AddSingleton<IBotControlRuntimeResolver, BotControlRuntimeResolver>()
            .AddSingleton<IBotControlCommandDispatcher, BotControlCommandDispatcher>()
            .AddSingleton<PlaylistBotControlHandler>()
            .AddSingleton<GuildSettingsBotControlHandler>()
            .AddSingleton<IBotControlContextResolver, BotControlContextResolver>()
            .AddSingleton<IBotControlResultFactory, BotControlResultFactory>()
            .AddSingleton<IBotControlDiscordResponseService, BotControlDiscordResponseService>()
            .AddSingleton<IBotControlWorker, BotControlWorker>()
            .AddSingleton<IReactionPlayback>(provider => provider.GetRequiredService<ILavaLinkService>())
            .AddSingleton<IGuildLanguageRepository, LegacyGuildLanguageRepository>()
            .AddSingleton<SetGuildLanguageUseCase>();
    }
}
