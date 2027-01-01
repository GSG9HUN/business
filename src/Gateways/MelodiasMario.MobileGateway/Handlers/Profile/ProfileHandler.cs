using MelodiasMario.MobileGateway.Public.Errors;
using MelodiasMario.MobileGateway.Public.Mapping;
using MelodiasMario.MobileGateway.Public.Requests.Profile;
using MelodiasMario.MobileGateway.Public.Responses.Profile;
using MelodiasMario.MobileGateway.Public.Results;

namespace MelodiasMario.MobileGateway.Handlers.Profile;

/// <summary>Handles profile and settings requests for the authenticated user.</summary>
public static class ProfileHandler
{
    public static async Task<IResult> GetMyProfile(
        HttpContext httpContext,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return Unauthorized();
        }

        var user = await identity.GetCurrentUserAsync(discordUserId, cancellationToken);

        if (user is null)
        {
            return UserNotFound();
        }

        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(MapUser(user)));
    }

    public static async Task<IResult> GetProfile(
        HttpContext httpContext,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return Unauthorized();
        }

        var profile = await identity.GetProfileAsync(discordUserId, cancellationToken);

        if (profile is null)
        {
            return UserNotFound();
        }

        var response = new ProfileResponse(MapUser(profile.User), MapSettings(profile.Settings));

        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(response));
    }

    public static async Task<IResult> UpdateSettings(
        HttpContext httpContext,
        UpdateProfileSettingsRequest request,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return Unauthorized();
        }

        var patch = new ProfileSettingsPatch(
            request.LanguageCode,
            request.Theme,
            request.HapticFeedbackEnabled,
            request.SoundEffectsEnabled,
            request.TelemetryEnabled);

        var result = await identity.UpdateProfileSettingsAsync(discordUserId, patch, cancellationToken);

        switch (result.Status)
        {
            case ProfileSettingsUpdateStatus.InvalidTheme:
                return InvalidInput("Invalid theme value. Allowed values: dark, light, system.");
            case ProfileSettingsUpdateStatus.InvalidLanguage:
                return InvalidInput("Invalid language code. Allowed values: en, hu.");
            case ProfileSettingsUpdateStatus.Success:
                var settings = result.Settings
                    ?? throw new InvalidOperationException("Successful update did not return settings.");

                return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(MapSettings(settings)));
            default:
                throw new ArgumentOutOfRangeException(nameof(result.Status));
        }
    }

    /// <summary>Rejects a request without a valid user.</summary>
    private static IResult Unauthorized()
    {
        return DomainToHttpMapper.ToHttpError(ApiErrorCode.Unauthorized, "Unauthorized Discord user.");
    }

    /// <summary>Reports a missing mobile profile.</summary>
    private static IResult UserNotFound()
    {
        return DomainToHttpMapper.ToHttpError(ApiErrorCode.NotFound, "Mobile app user was not found.");
    }

    /// <summary>Returns a validation error in the mobile response format.</summary>
    private static IResult InvalidInput(string message)
    {
        return DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, message);
    }

    private static ProfileUserResponse MapUser(UserProfile user)
    {
        return new ProfileUserResponse(
            user.DiscordUserId.ToString(),
            user.Username,
            user.GlobalName ?? user.Username,
            BuildUserAvatarUrl(user.DiscordUserId, user.AvatarHash),
            true,
            true);
    }

    private static ProfileSettingsResponse MapSettings(ProfileSettings settings)
    {
        return new ProfileSettingsResponse(
            settings.LanguageCode,
            settings.Theme,
            settings.HapticFeedbackEnabled,
            settings.SoundEffectsEnabled,
            settings.TelemetryEnabled,
            settings.UpdatedAtUtc);
    }

    private static string? BuildUserAvatarUrl(ulong discordUserId, string? avatarHash)
    {
        if (string.IsNullOrWhiteSpace(avatarHash))
        {
            return null;
        }

        var extension = avatarHash.StartsWith("a_", StringComparison.Ordinal) ? "gif" : "webp";

        return $"https://cdn.discordapp.com/avatars/{discordUserId}/{avatarHash}.{extension}?size=128";
    }
}
