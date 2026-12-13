using MelodiasMario.Playback.Core.MusicSettings.Models;

namespace MelodiasMario.Playback.Core.MusicSettings.UseCases;

public sealed class ConfigureMusicUseCase(
    IMusicSettingsRepository musicSettingsRepository,
    UpdateGuildSettingsUseCase updateGuildSettingsUseCase)
{
    public async Task<(GuildMusicControlSettingsRecord? Settings, bool Changed, string? Error)> ExecuteAsync(
        ulong guildId, ulong userId, string arguments, CancellationToken cancellationToken)
    {
        var parts = arguments.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts is ["show"])
        {
            return (await musicSettingsRepository.GetAsync(guildId, cancellationToken), false, null);
        }

        if (parts.Length != 2)
        {
            return (null, false, "InvalidGuildSettings");
        }

        var value = parts[1];
        GuildSettingsChange? change = parts[0].ToLowerInvariant() switch
        {
            "vote-skip" when TrySwitch(value, out var enabled) => new("voteSkip", enabled),
            "dj-role" => new("djRole", RoleId: value.Equals("clear", StringComparison.OrdinalIgnoreCase)
                ? null : value.StartsWith("<@&", StringComparison.Ordinal) && value.EndsWith('>') ? value[3..^1] : value),
            _ => null
        };
        if (change is null)
        {
            return (null, false, "InvalidGuildSettings");
        }

        var error = await updateGuildSettingsUseCase.ExecuteAsync(guildId, userId, change, null, null, cancellationToken);
        if (error is not null)
        {
            return (null, false, error);
        }

        return (await musicSettingsRepository.GetAsync(guildId, cancellationToken), true, null);
    }

    /// <summary>Accepts explicit text and slash boolean spellings.</summary>
    private static bool TrySwitch(string value, out bool enabled)
    {
        enabled = value.Equals("on", StringComparison.OrdinalIgnoreCase)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase);
        return enabled || value.Equals("off", StringComparison.OrdinalIgnoreCase)
            || value.Equals("false", StringComparison.OrdinalIgnoreCase);
    }
}
