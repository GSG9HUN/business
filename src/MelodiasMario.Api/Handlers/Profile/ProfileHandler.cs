using API.Errors;
using API.Mapping;
using API.Requests.Profile;
using API.Responses.Profile;
using API.Results;
using MelodiasMario.Application.Users;
using MelodiasMario.Application.Users.Models;
using MelodiasMario.Interface.Service.Persistence.Models.MobileApps;
using MelodiasMario.Interface.Service.Persistence.Models.MobileAppUserSettings;

namespace API.Handlers.Profile;

/// <summary>
/// Reads the authenticated user&apos;s profile and validates partial mobile settings updates.
/// </summary>
public static class ProfileHandler
{
    private const string AnimatedAvatarPrefix = "a_";
    private const string AnimatedAvatarExtension = "gif";
    private const string StaticAvatarExtension = "webp";
    private const int AvatarSize = 128;

    /// <summary>
    /// Returns the authenticated user&apos;s stored identity without loading settings.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="profileService">Owns profile lookup and validated settings patches.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> GetMyProfile(
        HttpContext httpContext,
        ProfileService profileService,
        CancellationToken cancellationToken
    )
    {
        var hasDiscordUser = ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId);

        if (!hasDiscordUser)
        {
            var failed = ApiResult<object>.Fail(ApiErrorCode.Unauthorized, "Unauthorized Discord user.");
            return DomainToHttpMapper.ToHttpResult(failed);
        }

        var user = await profileService.GetUserAsync(discordUserId, cancellationToken);

        if (user is null)
        {
            var failed = ApiResult<object>.Fail(ApiErrorCode.NotFound, "Mobile app user was not found.");
            return DomainToHttpMapper.ToHttpResult(failed);
        }

        var response = MapUser(user);
        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(response));
    }

    /// <summary>
    /// Returns the authenticated user&apos;s identity and persisted or default mobile settings.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="profileService">Owns profile lookup and validated settings patches.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> GetProfile(
        HttpContext httpContext,
        ProfileService profileService,
        CancellationToken cancellationToken
    )
    {
        var hasDiscordUser = ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId);

        if (!hasDiscordUser)
        {
            var failed = ApiResult<object>.Fail(ApiErrorCode.Unauthorized, "Unauthorized Discord user.");
            return DomainToHttpMapper.ToHttpResult(failed);
        }

        var profile = await profileService.GetProfileAsync(discordUserId, cancellationToken);

        if (profile is null)
        {
            var failed = ApiResult<object>.Fail(ApiErrorCode.NotFound, "Mobile app user was not found.");
            return DomainToHttpMapper.ToHttpResult(failed);
        }

        var response = new ProfileResponse(MapUser(profile.User), MapSettings(profile.Settings));
        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(response));
    }

    /// <summary>
    /// Normalizes supplied language and theme values and persists only the requested settings changes.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="request">The client request to validate and process.</param>
    /// <param name="profileService">Owns profile lookup and validated settings patches.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> UpdateSettings(
        HttpContext httpContext,
        UpdateProfileSettingsRequest request,
        ProfileService profileService,
        CancellationToken cancellationToken
    )
    {
        var hasDiscordUser = ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId);

        if (!hasDiscordUser)
        {
            var failed = ApiResult<object>.Fail(ApiErrorCode.Unauthorized, "Unauthorized Discord user.");
            return DomainToHttpMapper.ToHttpResult(failed);
        }

        var patch = new MobileAppUserSettingsPatchRecord(
            request.LanguageCode,
            request.Theme,
            request.HapticFeedbackEnabled,
            request.SoundEffectsEnabled,
            request.TelemetryEnabled
        );
        var (error, settings) = await profileService.UpdateSettingsAsync(discordUserId, patch, cancellationToken);

        if (error == ProfileSettingsError.InvalidTheme)
        {
            var failed = ApiResult<object>.Fail(
                ApiErrorCode.InvalidInput,
                "Invalid theme value. Allowed values: dark, light, system."
            );
            return DomainToHttpMapper.ToHttpResult(failed);
        }

        if (error == ProfileSettingsError.InvalidLanguage)
        {
            var failed = ApiResult<object>.Fail(
                ApiErrorCode.InvalidInput,
                $"Invalid language code. Allowed values: {MobileAppLanguageCode.SupportedValues}."
            );
            return DomainToHttpMapper.ToHttpResult(failed);
        }

        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(MapSettings(settings!)));
    }

    /// <summary>
    /// Maps a stored Discord user into a mobile profile with a display-name fallback and avatar URL.
    /// </summary>
    /// <param name="user">The user value for this operation.</param>
    /// <returns>The computed map user result.</returns>
    private static ProfileUserResponse MapUser(MobileAppUserRecord user)
    {
        return new ProfileUserResponse(
            user.DiscordUserId.ToString(),
            user.Username,
            user.GlobalName ?? user.Username,
            BuildUserAvatarUrl(user.DiscordUserId, user.AvatarHash),
            IsDiscordConnected: true,
            IsActive: true
        );
    }

    /// <summary>
    /// Maps stored mobile preferences and their update timestamp to the profile settings response.
    /// </summary>
    /// <param name="settings">The settings value for this operation.</param>
    /// <returns>The computed map settings result.</returns>
    private static ProfileSettingsResponse MapSettings(MobileAppUserSettingsRecord settings)
    {
        return new ProfileSettingsResponse(
            settings.LanguageCode,
            settings.Theme,
            settings.HapticFeedbackEnabled,
            settings.SoundEffectsEnabled,
            settings.TelemetryEnabled,
            settings.UpdatedAtUtc
        );
    }

    /// <summary>
    /// Builds a Discord CDN avatar URL, selecting GIF for animated avatar hashes.
    /// </summary>
    /// <param name="discordUserId">The discord user id value for this operation.</param>
    /// <param name="avatarHash">The avatar hash value for this operation.</param>
    /// <returns>The converted value, or null when the input is absent or cannot be represented.</returns>
    private static string? BuildUserAvatarUrl(ulong discordUserId, string? avatarHash)
    {
        if (string.IsNullOrWhiteSpace(avatarHash))
        {
            return null;
        }

        var extension = avatarHash.StartsWith(AnimatedAvatarPrefix, StringComparison.Ordinal)
            ? AnimatedAvatarExtension
            : StaticAvatarExtension;
        return $"https://cdn.discordapp.com/avatars/{discordUserId}/{avatarHash}.{extension}?size={AvatarSize}";
    }
}
