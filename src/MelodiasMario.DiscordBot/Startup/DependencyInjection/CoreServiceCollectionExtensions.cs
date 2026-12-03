using MelodiasMario.Configuration;
using MelodiasMario.Helper.Factory;
using MelodiasMario.Interface;
using MelodiasMario.Interface.Core;
using MelodiasMario.Interface.Discord;
using MelodiasMario.Interface.Service.BotControl;
using MelodiasMario.Interface.Service.IO;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Interface.Service.Presentation;
using MelodiasMario.IO;
using MelodiasMario.Presentation.Embeds;
using MelodiasMario.Presentation.Messaging;
using MelodiasMario.Presentation.Pagination;
using MelodiasMario.Presentation.Results;
using MelodiasMario.Service;
using MelodiasMario.Service.BotControl;
using MelodiasMario.Service.Core;
using MelodiasMario.Service.Presentation;
using MelodiasMario.Service.ReactionHandler;
using MelodiasMario.Wrapper.Discord;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Startup.DependencyInjection;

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
        return services.AddSingleton(botSettings)
            .AddSingleton(Microsoft.Extensions.Options.Options.Create(botSettings))
            .AddSingleton<Func<IEnumerable<ICommand>>>(provider => () => provider.GetServices<ICommand>())
            .AddSingleton<ICommandRegistry, CommandRegistry>()
            .AddSingleton<IFileSystem, PhysicalFileSystem>()
            .AddSingleton<IDiscordMessageFactory, DiscordMessageWrapperFactory>()
            .AddSingleton<DiscordClientEventHandler>()
            .AddSingleton<BotService>()
            .AddSingleton<IBotControlCommandDispatcher, BotCommandExecutionAdapter>()
            .AddSingleton<PlaylistBotControlHandler>()
            .AddSingleton<IBotControlContextResolver, BotControlContextResolver>()
            .AddSingleton<IBotControlResultFactory, BotControlResultFactory>()
            .AddSingleton<IBotControlDiscordResponseService, BotControlDiscordResponseService>()
            .AddSingleton<IBotControlWorker, BotControlWorker>()
            .AddSingleton<ReactionActionDispatcher>()
            .AddSingleton<ReactionContextFactory>()
            .AddSingleton(provider => new ReactionControlMessageService(provider.GetRequiredService<ILocalizationService>(), provider.GetRequiredService<IResponseBuilder>(), provider.GetRequiredService<ILogger<ReactionControlMessageService>>()))
            .AddSingleton<ReactionHandlerService>()
            .AddSingleton<CommandHandlerService>()
            .AddSingleton<PlaylistPageBuilder>()
            .AddSingleton<QueuePageBuilder>()
            .AddSingleton<DiscordEmbedFactory>()
            .AddSingleton<DiscordResponseSender>()
            .AddSingleton<DiscordResponseTitleResolver>()
            .AddSingleton<DiscordResultPresenter>()
            .AddSingleton<IResponseBuilder, ResponseBuilder>()
            .AddSingleton<IHelpResponseBuilder, HelpResponseBuilder>()
            .AddSingleton<DiscordPaginationService>()
            .AddSingleton<ICommandHelper, CommandValidationService>()
            .AddSingleton<IValidationService, ValidationService>()
            .AddSingleton<IUserValidationService, ValidationService>()
            .AddSingleton<ILocalizationService, LocalizationService>();
    }
}
