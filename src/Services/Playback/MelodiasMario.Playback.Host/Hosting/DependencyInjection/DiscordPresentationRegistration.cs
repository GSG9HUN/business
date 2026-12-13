using DC_bot.Configuration;
using DC_bot.Helper.Factory;
using DC_bot.Interface;
using DC_bot.Interface.Core;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.IO;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Presentation;
using DC_bot.IO;
using DC_bot.Service;
using DC_bot.Service.Core;
using DC_bot.Service.Presentation;
using DC_bot.Service.ReactionHandler;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Hosting.DependencyInjection;

public static class DiscordPresentationRegistration
{
    public static IServiceCollection AddDiscordPresentation(
        this IServiceCollection services, BotSettings botSettings, bool identityOwnerEnabled)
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
            .AddSingleton(provider => new LocalizationService(
                provider.GetRequiredService<ILogger<LocalizationService>>(),
                provider.GetRequiredService<IFileSystem>(),
                identityOwnerEnabled))
            .AddSingleton<ILocalizationService>(provider => provider.GetRequiredService<LocalizationService>());
    }
}
