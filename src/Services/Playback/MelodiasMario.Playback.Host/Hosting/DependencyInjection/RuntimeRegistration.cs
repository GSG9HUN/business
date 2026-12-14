using DC_bot.Configuration;
using DC_bot.Interface.Service.BotControl;
using DC_bot.Interface.Service.Music;
using DC_bot.Service;
using DC_bot.Service.BotControl;
using DC_bot.Service.Localization;
using DC_bot.Wrapper.Discord;
using MelodiasMario.Playback.Host.Hosting.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DC_bot.Startup.DependencyInjection;

public static class RuntimeRegistration
{
    public static IServiceCollection AddDiscordRuntimeServices(this IServiceCollection services, BotSettings botSettings, bool identityOwnerEnabled)
    {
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
            .AddSingleton<IReactionPlayback>(provider => provider.GetRequiredService<ILavaLinkService>());
    }
}
