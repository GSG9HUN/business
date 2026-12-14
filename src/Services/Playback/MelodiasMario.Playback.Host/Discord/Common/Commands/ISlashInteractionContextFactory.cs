using DSharpPlus.Commands;

namespace MelodiasMario.Playback.Host.Discord.Common.Commands;

/// <summary>
/// Defines the slash interaction context factory boundary so callers are independent of its concrete implementation.
/// </summary>
public interface ISlashInteractionContextFactory
{

    /// <summary>
    /// Constructs the adapter or runtime object from supplied context and dependencies.
    /// </summary>
    /// <param name="context">The context supplied for this operation.</param>
    /// <returns>The value produced for the supplied operation context.</returns>
    ISlashInteractionContext Create(CommandContext context);
}
