using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Common.Reactions;
using MelodiasMario.Playback.Host.Hosting.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Hosting.DependencyInjection;

public static class DiscordPresentationRegistration
{
    public static IServiceCollection AddDiscordPresentation(
        this IServiceCollection services, BotSettings botSettings)
    {
        return services.AddSingleton(botSettings)
            .AddSingleton(Microsoft.Extensions.Options.Options.Create(botSettings))
            .AddSingleton<Func<IEnumerable<ICommand>>>(provider => () => provider.GetServices<ICommand>())
            .AddSingleton<ICommandRegistry, CommandRegistry>()
            .AddSingleton<IFileSystem, PhysicalFileSystem>()
            .AddSingleton<IDiscordMessageFactory, DiscordMessageWrapperFactory>()
            .AddSingleton<ReactionActionDispatcher>()
            .AddSingleton<ReactionContextFactory>()
            .AddSingleton(provider => new ReactionControlMessageService(provider.GetRequiredService<ILocalizationService>(), provider.GetRequiredService<IResponseBuilder>(), provider.GetRequiredService<ILogger<ReactionControlMessageService>>()))
            .AddSingleton<ReactionHandlerService>()
            .AddSingleton<CommandHandlerService>()
            .AddSingleton<IResponseBuilder, ResponseBuilder>()
            .AddSingleton<IHelpResponseBuilder, HelpResponseBuilder>()
            .AddSingleton<DiscordPaginationService>()
            .AddSingleton<ICommandHelper, CommandValidationService>()
            .AddSingleton<IValidationService, ValidationService>()
            .AddSingleton<IUserValidationService, ValidationService>()
            .AddSingleton<LocalizationService>()
            .AddSingleton<ILocalizationService>(provider => provider.GetRequiredService<LocalizationService>());
    }
}
