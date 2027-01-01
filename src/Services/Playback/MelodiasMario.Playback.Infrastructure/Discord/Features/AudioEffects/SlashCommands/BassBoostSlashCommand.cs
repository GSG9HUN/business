using System.ComponentModel;
using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;

namespace MelodiasMario.Playback.Host.Discord.Features.AudioEffects.SlashCommands;

/// <summary>Routes /bassboost through the shared text-command pipeline.</summary>
/// <param name="slashCommandExecutor">Executes the shared command with deferred acknowledgement.</param>
/// <param name="contextFactory">Adapts the SDK context.</param>
public sealed class BassBoostSlashCommand(
    ISlashCommandExecutor slashCommandExecutor,
    ISlashInteractionContextFactory contextFactory)
{

    /// <summary>Show or change bass emphasis: off, low, medium, high.</summary>
    /// <param name="context">The SDK interaction context.</param>
    /// <param name="level">The optional value; omitted values inspect the current state.</param>
    /// <returns>The asynchronous shared command execution.</returns>
    [Command(CommandNames.BassBoost)]
    [Description("Show or change bass emphasis: off, low, medium, high")]
    public Task BassBoost(
        SlashCommandContext context,
        [Parameter("level")][Description("Show or change bass emphasis: off, low, medium, high")] string? level = null)
    {
        return ExecuteAsync(contextFactory.Create(context), level);
    }

    /// <summary>Runs the localized shared command after guild validation and acknowledgement.</summary>
    /// <param name="context">The adapted interaction context.</param>
    /// <param name="argument">The invariant argument or null for inspection.</param>
    /// <returns>The asynchronous shared command execution.</returns>
    public Task ExecuteAsync(ISlashInteractionContext context, string? argument)
    {
        return slashCommandExecutor.ExecuteAsync(new SlashCommandExecutionRequest(
            "bassboost", context, argument, RequireGuild: true, Defer: true, EnsureDeferredResponse: true), default);
    }
}
