using DSharpPlus.Commands.Processors.SlashCommands.ArgumentModifiers;

namespace MelodiasMario.Playback.Host.Discord.Features.Guilds.SlashCommands;

/// <summary>
/// Identifies a language offered by the language slash command.
/// </summary>
public enum SlashLanguage
{

    /// <summary>
    /// English is selected.
    /// </summary>
    [ChoiceDisplayName("en")]
    Eng,

    /// <summary>
    /// Hungarian is selected.
    /// </summary>
    [ChoiceDisplayName("hu")]
    Hu
}
