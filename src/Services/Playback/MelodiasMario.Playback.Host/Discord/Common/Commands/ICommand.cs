using MelodiasMario.Playback.Host.Discord.Common.Adapters;

namespace MelodiasMario.Playback.Host.Discord.Common.Commands;

/// <summary>
/// Defines the command boundary so callers are independent of its concrete implementation.
/// </summary>
public interface ICommand
{

    /// <summary>
    /// The display name.
    /// </summary>
    string Name
    {
        get;
    }

    /// <summary>Additional lookup names never appear as separate commands in help.</summary>
    IReadOnlyList<string> Aliases => [];

    /// <summary>
    /// The localized command description shown by help output.
    /// </summary>
    string Description
    {
        get;
    }

    /// <summary>Gets the catalog key used to resolve this command description in the requesting guild language.</summary>
    string DescriptionKey => $"{Name}_command_description";

    /// <summary>
    /// Executes the registered text command using the supplied message and its response boundary.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <returns>A task representing completion of this operation.</returns>
    Task ExecuteAsync(IDiscordMessage message);
}
