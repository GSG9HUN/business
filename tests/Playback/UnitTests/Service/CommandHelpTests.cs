using DC_bot.Commands.TextCommands.Utility;
using DC_bot.Configuration;
using DC_bot.Constants;
using DC_bot.Interface;
using DC_bot.Interface.Core;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Interface.Service.Presentation.Models;
using DC_bot.Interface.Service.SlashCommands;
using DC_bot.Service;
using DC_bot.Service.Core;
using DC_bot.Service.SlashCommands;
using DC_bot.Startup.DependencyInjection;
using MelodiasMario.Playback.Host.Hosting.DependencyInjection;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DC_bot_tests.UnitTests.Service;

[Trait("Category", "Unit")]
public sealed class CommandHelpTests
{
    [Fact]
    public async Task ProductionRegistrySharesFiftyCommandsAcrossSevenLocalizedCategories()
    {
        var services = new ServiceCollection().AddLogging()
            .AddDiscordPresentation(new BotSettings { Prefix = "?" }, identityOwnerEnabled: true)
            .AddCommandServices()
            .AddHttpClient()
            .AddSingleton<PlaybackRemoteProbe>();
        // Catalog tests need the registered names and description keys without opening Discord or Lavalink.
        var adapters = services.Where(item => item.ServiceType == typeof(ICommand)).ToArray();
        foreach (var adapter in adapters)
        {
            if (adapter.ImplementationType == typeof(HelpCommand)
                || adapter.ImplementationType == typeof(PingCommand)
                || adapter.ImplementationType == typeof(TagCommand))
            {
                continue;
            }

            services.Remove(adapter);
            var constructor = Assert.Single(adapter.ImplementationType!.GetConstructors());
            services.AddSingleton((ICommand)constructor.Invoke(new object?[constructor.GetParameters().Length]));
        }

        await using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<ICommandRegistry>();
        var help = provider.GetRequiredService<IHelpResponseBuilder>();
        var names = typeof(CommandNames).GetFields().Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!).Order().ToArray();
        Assert.Equal(50, names.Length);
        Assert.Equal(names, registry.Commands.Select(item => item.Name).Order());
        Assert.IsType<SlashCommandExecutor>(provider.GetRequiredService<ISlashCommandExecutor>());
        var modules = services.Select(item => item.ServiceType)
            .Where(type => type.Name.EndsWith("SlashCommand", StringComparison.Ordinal)).ToArray();
        Assert.Equal(41, modules.Length);
        Assert.All(modules, type => Assert.IsType(type, provider.GetRequiredService(type)));
        var home = help.Create(42, null)!;
        Assert.Equal(7, home.Catalog.Select(item => item.Category).Distinct().Count());
        Assert.Contains("?help", home.Page.Description);
        Assert.Equal(50, home.Page.TotalItems);
        var utilities = help.Navigate(home, HelpNavigationAction.Category, ((int)HelpCategory.Utilities).ToString())!;
        Assert.Contains("ping", utilities.Page.Description);
        Assert.Null(help.Navigate(utilities, HelpNavigationAction.Command, "play"));
        var details = help.Navigate(utilities, HelpNavigationAction.Command, "ping")!;
        Assert.Contains("?ping", details.Page.Description);
        Assert.Contains("Slash: /ping", details.Page.Description);
        Assert.Equal(utilities.Navigation, help.Navigate(details, HelpNavigationAction.Back, null)!.Navigation);
        Assert.Null(help.Create(42, "not-registered"));
        var localization = provider.GetRequiredService<LocalizationService>();
        localization.ApplyOwnerLanguage(43, "hu");
        Assert.Contains("Használat: ?ping", help.Create(43, "PING")!.Page.Description);
        Assert.Contains("Usage: ?ping", help.Create(42, "ping")!.Page.Description);

        foreach (var name in names)
        {
            foreach (var guildId in new ulong[] { 42, 43 })
            {
                var page = help.Create(guildId, name)!;
                Assert.DoesNotContain("_command_usage", page.Page.Description);
                Assert.DoesNotContain("_command_description", page.Page.Description);
                Assert.NotEmpty(help.BuildMessage(page, "test", false).Components);
            }
        }
    }

    [Fact]
    public void AliasesResolveToOneCanonicalEntryAndCollisionsFailFast()
    {
        var command = new Mock<ICommand>();
        command.SetupGet(x => x.Name).Returns("ping");
        command.SetupGet(x => x.Aliases).Returns(["check"]);
        var registry = new CommandRegistry(() => [command.Object]);
        Assert.True(registry.TryGetCommand("CHECK", out var resolved));
        Assert.Same(Assert.Single(registry.Commands), resolved);
        command.SetupGet(x => x.Aliases).Returns(["Ping"]);
        Assert.Throws<ArgumentException>(() => new CommandRegistry(() => [command.Object]).Commands);
    }
}
