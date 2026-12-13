using DC_bot.Configuration;
using DC_bot.Interface.Service.BotControl;
using DC_bot.Interface.Service.Music;
using DC_bot.Service;
using DC_bot.Service.BotControl;
using DC_bot.Service.Localization;
using DC_bot.Wrapper.Discord;
using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Core.Language.UseCases;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Host.Hosting.DependencyInjection;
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
    /// <returns>The service collection with these registrations, allowing further composition.</returns>
    public static IServiceCollection AddCoreBotServices(this IServiceCollection services, BotSettings botSettings)
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();

        var identityOwnerEnabled = configuration.GetValue<bool>("IdentityOwner:Enabled");

        if (identityOwnerEnabled)
        {
            services.AddSingleton(InternalClientSettings.Read(configuration, "playback", "identity"));
            services.AddHttpClient("IdentityLanguage", client => client.Timeout = TimeSpan.FromSeconds(10))
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
                {
                    AllowAutoRedirect = false,
                    UseCookies = false
                })
                .RedactLoggedHeaders(_ => true);
            services.AddSingleton<IdentityLanguageClient>();
        }

        return services.AddDiscordPresentation(botSettings, identityOwnerEnabled)
            .AddSingleton<DiscordClientEventHandler>()
            .AddSingleton<BotService>()
            .AddSingleton<IBotControlRuntimeResolver, BotControlRuntimeResolver>()
            .AddSingleton<IBotControlCommandDispatcher, BotControlCommandDispatcher>()
            .AddSingleton<PlaylistBotControlHandler>()
            .AddSingleton<IGuildPremiumAccess, GuildPremiumAccess>()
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
