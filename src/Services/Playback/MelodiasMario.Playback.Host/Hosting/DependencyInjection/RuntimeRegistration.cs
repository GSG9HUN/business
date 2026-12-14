using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Reactions;
using MelodiasMario.Playback.Host.Hosting.Configuration;
using MelodiasMario.Playback.Host.Runtime;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.BotControl;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music;
using MelodiasMario.Playback.Host.Runtime.BotControl;
using MelodiasMario.Playback.Infrastructure.BotCommands;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Playback.Host.Hosting.DependencyInjection;

public static class RuntimeRegistration
{
    public static IServiceCollection AddDiscordRuntimeServices(this IServiceCollection services, BotSettings botSettings)
    {
        return services.AddDiscordPresentation(botSettings)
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
