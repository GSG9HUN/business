using System.ComponentModel;
using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;

namespace MelodiasMario.Playback.Host.Discord.Features.Queue.SlashCommands;

/// <summary>
/// Adapts the history slash command to shared command execution and interaction acknowledgement.
/// </summary>
/// <param name="slashCommandExecutor">The slash command executor dependency used by this boundary.</param>
/// <param name="contextFactory">The slash interaction context factory dependency used by this boundary.</param>
public sealed class HistorySlashCommand(
    ISlashCommandExecutor slashCommandExecutor,
    ISlashInteractionContextFactory contextFactory)
{

    /// <summary>
    /// Adapts the history slash route to its shared handler and interaction response policy.
    /// </summary>
    /// <param name="context">The context supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    [Command(CommandNames.History)]
    [Description("View recent playback batches")]
    public Task History(SlashCommandContext context) => ExecuteAsync(contextFactory.Create(context));

    /// <summary>
    /// Routes the slash interaction through the shared command executor and acknowledgement policy.
    /// </summary>
    /// <param name="context">The slash interaction context dependency used by this boundary.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public Task ExecuteAsync(ISlashInteractionContext context) => slashCommandExecutor.ExecuteAsync(new SlashCommandExecutionRequest(CommandNames.History, context, RequireGuild: true, Defer: true, EnsureDeferredResponse: true), default);
}
