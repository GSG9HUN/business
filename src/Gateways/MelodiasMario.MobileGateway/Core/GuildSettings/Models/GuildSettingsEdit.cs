using System.Globalization;

namespace MelodiasMario.MobileGateway.Core.GuildSettings.Models;

/// <summary>Validates an individual settings edit independently of transport and of the command payload.</summary>
public sealed record GuildSettingsEdit(string Setting, bool? Enabled, string? RoleId)
{
    internal const string InvalidSettings = "InvalidGuildSettings";
    internal const string ManagementRequired = "ManageGuildRequired";
    private const string UnknownRole = "UnknownGuildRole";
    private const string Persistent = "persistent";
    private const string Autoplay = "autoplay";
    private const string VoteSkip = "voteSkip";
    private const string DjRole = "djRole";

    /// <summary>Accepts a single toggle or an optional nonzero role identifier, never both.</summary>
    internal bool IsWellFormed() =>
        Setting switch
        {
            Persistent or Autoplay or VoteSkip => Enabled.HasValue && RoleId is null,
            DjRole => !Enabled.HasValue && (RoleId is null || IsValidRoleId(RoleId)),
            _ => false
        };

    /// <summary>Checks management permission before disclosing whether a selected role exists.</summary>
    internal string? Validate(bool canManage, IEnumerable<string> roleIds)
    {
        if (!IsWellFormed())
        {
            return InvalidSettings;
        }

        if (!canManage)
        {
            return ManagementRequired;
        }

        return RoleId is not null && !roleIds.Contains(RoleId, StringComparer.Ordinal) ? UnknownRole : null;
    }

    /// <summary>Rejects signs and surrounding whitespace in Discord identifiers.</summary>
    private static bool IsValidRoleId(string value) =>
        ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var roleId) && roleId != 0;
}
