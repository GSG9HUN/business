using DC_bot.Configuration;
using DC_bot.Constants;
using DC_bot.Interface;
using DC_bot.Interface.Core;
using DC_bot.Interface.Service.BotControl;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Interface.Service.Presentation.Models;
using DC_bot.Interface.Service.SlashCommands;
using DC_bot.Service;
using DC_bot.Service.Core;
using DC_bot.Service.Music.Lifecycle.Recovery;
using DC_bot.Service.ReactionHandler;
using DC_bot.Service.SlashCommands;
using DC_bot.Startup;
using DSharpPlus.Clients;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace DC_bot_tests.UnitTests.Service;

[Trait("Category", "Unit")]
public sealed class CommandHelpTests
{
    [Fact]
    public async Task ProductionRegistrySharesFiftyCommandsAcrossSevenLocalizedCategories()
    {
        var services = BotServiceProviderFactory.Register(
            new BotSettings { Token = "test-token", Prefix = "?" },
            new LavalinkSettings { Hostname = "localhost", Password = "test" },
            "Host=localhost;Database=offline;Username=test");
        services.AddSingleton(Options.Create(new PlaybackLifecycleOptions
        {
            JoinDeadline = TimeSpan.FromSeconds(30),
            LeaveDeadline = TimeSpan.FromSeconds(15)
        }));
        services.AddSingleton(Mock.Of<IShardOrchestrator>());
        await using var provider = services.BuildServiceProvider();
        // Resolve the complete startup graph without opening a Discord gateway or running either worker.
        Assert.NotNull(provider.GetRequiredService<IBotControlWorker>());
        Assert.NotNull(provider.GetRequiredService<PlaybackRecoveryWorker>());
        Assert.NotNull(provider.GetRequiredService<ReactionHandlerService>());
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
