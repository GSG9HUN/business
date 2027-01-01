using MelodiasMario.Identity.Api.Models;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Users.Models;

namespace MelodiasMario.Identity.Api;

/// <summary>Maps the gateway's JSON field set explicitly, keeping domain and wire models independent.</summary>
internal static class IdentityPayloadMapper
{
    /// <summary>Keeps an unsuccessful exchange or refresh as a null payload.</summary>
    internal static SessionReply? ToReply(this AuthSession? session)
    {
        return session is null
            ? null
            : new SessionReply(session.AccessToken, session.RefreshToken, session.ExpiresInSeconds, session.ExpiresAtMillis);
    }

    /// <summary>Projects the user's stored Discord metadata.</summary>
    internal static UserReply ToReply(this UserProfile user)
    {
        return new UserReply(user.DiscordUserId, user.Username, user.GlobalName, user.AvatarHash, user.CreatedAtUtc, user.LastLoginAtUtc);
    }

    /// <summary>Projects a complete profile only for a known user.</summary>
    internal static ProfileReply? ToReply(this ProfileDetails? profile)
    {
        return profile is null ? null : new ProfileReply(profile.User.ToReply(), profile.Settings.ToReply());
    }

    /// <summary>Preserves the distinction between an omitted preference and a supplied false value.</summary>
    internal static ProfileSettingsPatch ToPatch(this SettingsChange change)
    {
        return new ProfileSettingsPatch(
            change.LanguageCode,
            change.Theme,
            change.HapticFeedbackEnabled,
            change.SoundEffectsEnabled,
            change.TelemetryEnabled
        );
    }

    /// <summary>Retains numeric update status and optional settings.</summary>
    internal static SettingsUpdateReply ToReply(this ProfileSettingsUpdateResult update)
    {
        return new SettingsUpdateReply((int)update.Status, update.Settings?.ToReply());
    }

    /// <summary>Maps the authorized membership to its existing wire representation.</summary>
    internal static GuildReply ToReply(this GuildMembership membership)
    {
        return new GuildReply(
            membership.GuildId,
            membership.Name,
            membership.IconHash,
            membership.Permissions,
            membership.IsOwner,
            membership.LastSeenAtUtc
        );
    }

    /// <summary>Retains numeric access status without fabricating a missing membership.</summary>
    internal static GuildDetailReply ToReply(this GuildLookupResult lookup)
    {
        return new GuildDetailReply((int)lookup.Status, lookup.Membership?.ToReply());
    }

    /// <summary>Projects persisted settings with the original update timestamp.</summary>
    private static SettingsReply ToReply(this ProfileSettings settings)
    {
        return new SettingsReply(
            settings.DiscordUserId,
            settings.LanguageCode,
            settings.Theme,
            settings.HapticFeedbackEnabled,
            settings.SoundEffectsEnabled,
            settings.TelemetryEnabled,
            settings.UpdatedAtUtc
        );
    }
}
