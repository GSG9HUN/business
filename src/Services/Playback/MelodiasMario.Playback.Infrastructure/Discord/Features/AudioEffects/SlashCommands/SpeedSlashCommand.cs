using System.ComponentModel;
using System.Globalization;
using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;

namespace MelodiasMario.Playback.Host.Discord.Features.AudioEffects.SlashCommands;

/// <summary>Routes /speed through the shared text-command pipeline.</summary>
/// <param name="slashCommandExecutor">Executes the shared command with deferred acknowledgement.</param>
/// <param name="contextFactory">Adapts the SDK context.</param>
public sealed class SpeedSlashCommand(
    ISlashCommandExecutor slashCommandExecutor,
    ISlashInteractionContextFactory contextFactory)
{

    /// <summary>Show or change speed (0.5-2.0).</summary>
    /// <param name="context">The SDK interaction context.</param>
    /// <param name="multiplier">The optional value; omitted values inspect the current state.</param>
    /// <returns>The asynchronous shared command execution.</returns>
    [Command(CommandNames.Speed)]
    [Description("Show or change speed (0.5-2.0)")]
    public Task Speed(
        SlashCommandContext context,
        [Parameter("multiplier")][Description("Show or change speed (0.5-2.0)")] double? multiplier = null)
    {
        return ExecuteAsync(contextFactory.Create(context), multiplier?.ToString("R", CultureInfo.InvariantCulture));
    }

    /// <summary>Runs the localized shared command after guild validation and acknowledgement.</summary>
    /// <param name="context">The adapted interaction context.</param>
    /// <param name="argument">The invariant argument or null for inspection.</param>
    /// <returns>The asynchronous shared command execution.</returns>
    public Task ExecuteAsync(ISlashInteractionContext context, string? argument)
    {
        return slashCommandExecutor.ExecuteAsync(new SlashCommandExecutionRequest(
            "speed", context, argument, RequireGuild: true, Defer: true, EnsureDeferredResponse: true), default);
    }
}
