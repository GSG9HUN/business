using DC_bot.Commands.TextCommands.Utility;
using DC_bot.Configuration;
using DC_bot.Interface;
using DC_bot.Interface.Core;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.SlashCommands;
using DC_bot.IO;
using DC_bot.Service;
using DC_bot.Service.Core;
using DC_bot.Service.Presentation;
using DC_bot.Service.SlashCommands;
using DC_bot.Wrapper.SlashCommands;
using DSharpPlus.Entities;
using MelodiasMario.Playback.Host.Discord.Features.Utility.UseCases;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace MelodiasMario.Playback.Tests.UnitTests.Utility;

internal sealed class UtilityFixture : IAsyncDisposable
{
    internal Mock<IDiscordGuild> Guild { get; } = new();
    internal Mock<IDiscordMessage> Message { get; } = new();
    internal Mock<ISlashInteractionContext> Interaction { get; } = new();
    internal Mock<IUserValidationService> Users { get; } = new();
    internal List<DiscordEmbed> Replies { get; } = [];
    internal ICommandRegistry Registry
    {
        get;
    }
    internal ISlashCommandExecutor Executor
    {
        get;
    }
    internal DiscordPaginationService Pagination
    {
        get;
    }

    internal UtilityFixture()
    {
        var user = Mock.Of<IDiscordUser>(item => item.Id == 12);
        Guild.SetupGet(item => item.Id).Returns(42UL);
        var channel = Mock.Of<IDiscordChannel>(item => item.Guild == Guild.Object);
        Message.SetupProperty(item => item.Content);
        Message.SetupGet(item => item.Author).Returns(user);
        Message.SetupGet(item => item.Channel).Returns(channel);
        Message.Setup(item => item.RespondAsync(It.IsAny<DiscordEmbed>()))
            .Callback<DiscordEmbed>(Replies.Add).Returns(Task.CompletedTask);
        Interaction.SetupGet(item => item.User).Returns(user);
        Interaction.SetupGet(item => item.Channel).Returns(channel);
        Interaction.SetupGet(item => item.Guild).Returns(Guild.Object);
        Interaction.SetupGet(item => item.GuildId).Returns(42UL);
        Interaction.SetupGet(item => item.HasResponded).Returns(() => Replies.Count > 0);
        Interaction.SetupGet(item => item.IsDeferred).Returns(true);
        Interaction.Setup(item => item.RespondAsync(It.IsAny<DiscordEmbed>()))
            .Callback<DiscordEmbed>(Replies.Add).Returns(Task.CompletedTask);
        Interaction.Setup(item => item.CreateMessage(It.IsAny<string>(), It.IsAny<string?>()))
            .Returns((string name, string? argument) =>
                new SlashInteractionMessageWrapper(argument is null ? name : $"{name} {argument}", Interaction.Object));

        var localization = new LocalizationService(NullLogger<LocalizationService>.Instance, new PhysicalFileSystem(), true);
        var commands = new List<ICommand>();
        Registry = new CommandRegistry(() => commands);
        var settings = Options.Create(new BotSettings { Prefix = "!" });
        var responses = new ResponseBuilder(localization, botSettings: settings, commandRegistry: Registry);
        var help = new HelpResponseBuilder(Registry, localization, settings);
        Pagination = new DiscordPaginationService(responses, localization, NullLogger<DiscordPaginationService>.Instance, help);
        commands.Add(new PingCommand(new PingUseCase(Users.Object, responses), localization));
        commands.Add(new TagCommand(new TagUseCase(Users.Object, responses), localization));
        commands.Add(new HelpCommand(new HelpUseCase(Users.Object, responses, help, Pagination), localization));
        Executor = new SlashCommandExecutor(Registry, NullLogger<SlashCommandExecutor>.Instance, localization, responses);
    }

    internal Task TextAsync(string name, string text)
    {
        Message.Object.Content = text;
        Assert.True(Registry.TryGetCommand(name, out var command));
        return command.ExecuteAsync(Message.Object);
    }

    public ValueTask DisposeAsync() => Pagination.DisposeAsync();
}
