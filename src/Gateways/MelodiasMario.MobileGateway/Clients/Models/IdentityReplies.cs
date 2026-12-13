namespace MelodiasMario.MobileGateway.Clients.Models;

public sealed record AuthSession(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    long ExpiresAtMillis);

public sealed record UserProfile(
    ulong DiscordUserId,
    string Username,
    string? GlobalName,
    string? AvatarHash,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset LastLoginAtUtc);

public sealed record GuildMembership(
    ulong GuildId,
    string Name,
    string? IconHash,
    ulong Permissions,
    bool IsOwner,
    DateTimeOffset LastSeenAtUtc);

public sealed record GuildLookupResult([property: System.Text.Json.Serialization.JsonRequired] GuildAccessStatus Status, GuildMembership? Membership);

public enum GuildAccessStatus
{
    Allowed,
    NotFound,
    Forbidden,
    PremiumRequired
}

public sealed record ProfileDetails(UserProfile User, ProfileSettings Settings);

public sealed record ProfileSettings(
    ulong DiscordUserId,
    string LanguageCode,
    string Theme,
    bool HapticFeedbackEnabled,
    bool SoundEffectsEnabled,
    bool TelemetryEnabled,
    DateTimeOffset UpdatedAtUtc);

public sealed record ProfileSettingsPatch(
    string? LanguageCode,
    string? Theme,
    bool? HapticFeedbackEnabled,
    bool? SoundEffectsEnabled,
    bool? TelemetryEnabled);

public sealed record ProfileSettingsUpdateResult(
    ProfileSettingsUpdateStatus Status,
    ProfileSettings? Settings);

public enum ProfileSettingsUpdateStatus
{
    Success,
    InvalidTheme,
    InvalidLanguage
}

public static class RequesterName
{
    public static string? Plain(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("<@", StringComparison.Ordinal) ? null : trimmed;
    }
}
