namespace MelodiasMario.Playback.Core.MusicSettings.Models;

/// <summary>Changes exactly one guild preference; null RoleId clears the DJ role.</summary>
/// <param name="Setting">Persistent voice, autoplay, voteSkip or djRole.</param>
/// <param name="Enabled">Absolute boolean value for a toggle.</param>
/// <param name="RoleId">Discord role identifier for djRole, or null to clear it.</param>
public sealed record GuildSettingsChange(string Setting, bool? Enabled = null, string? RoleId = null)
{
    /// <summary>Rejects unknown settings, ambiguous values and malformed role identifiers.</summary>
    public bool IsWellFormed()
    {
        return Setting switch
        {
            "persistent" or "autoplay" or "voteSkip" => Enabled.HasValue && RoleId is null,
            "djRole" => Enabled is null && (RoleId is null || ulong.TryParse(RoleId, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var roleId) && roleId != 0),
            _ => false
        };
    }
}
