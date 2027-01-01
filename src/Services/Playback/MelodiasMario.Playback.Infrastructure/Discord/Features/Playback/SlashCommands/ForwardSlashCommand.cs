using System.ComponentModel;
using System.Globalization;
using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;

namespace MelodiasMario.Playback.Host.Discord.Features.Playback.SlashCommands;

/// <summary>Adapts /forward to the existing shared text-command execution pipeline.</summary>
/// <param name="slashCommandExecutor">Executes the shared command with interaction acknowledgement.</param>
/// <param name="contextFactory">Adapts the SDK interaction context.</param>
public sealed class ForwardSlashCommand(
    ISlashCommandExecutor slashCommandExecutor,
    ISlashInteractionContextFactory contextFactory)
{
    private const string CommandName = CommandNames.Forward;

    /// <summary>Move forward by a number of seconds through the shared command handler.</summary>
    /// <param name="context">The SDK slash interaction.</param>
    /// <param name="seconds">The seconds passed to the shared text command.</param>
    /// <returns>The asynchronous shared command execution.</returns>
    [Command(CommandNames.Forward)]
    [Description("Move forward by a number of seconds")]
    public Task Forward(
        SlashCommandContext context,
        [Parameter("seconds")][Description("Move forward by a number of seconds")] int seconds)
    {
        return ExecuteAsync(contextFactory.Create(context), seconds.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Routes the slash request through existing guild validation and deferred acknowledgement.</summary>
    /// <param name="context">The adapted slash interaction.</param>
    /// <param name="argument">The invariant text argument, or null for a volume query.</param>
    /// <returns>The asynchronous shared command execution.</returns>
    public Task ExecuteAsync(ISlashInteractionContext context, string? argument)
    {
        return slashCommandExecutor.ExecuteAsync(
            new SlashCommandExecutionRequest(CommandName, context, argument,
                RequireGuild: true, Defer: true, EnsureDeferredResponse: true), default);
    }
}
