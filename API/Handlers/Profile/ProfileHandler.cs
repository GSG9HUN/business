using API.Errors;
using API.Mapping;
using API.Requests.Profile;
using API.Responses.Profile;
using API.Results;
using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users.Models;
using MelodiasMario.Identity.Core.Users.UseCases;

namespace API.Handlers.Profile;

/// <summary>
/// Maps profile operations to the existing public HTTP contract.
/// </summary>
public static class ProfileHandler
{
    public static async Task<IResult> GetMyProfile(
        HttpContext httpContext,
        IGetCurrentUserUseCase getCurrentUserUseCase,
        CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return Unauthorized();
        }

        var user = await getCurrentUserUseCase.ExecuteAsync(discordUserId, cancellationToken);

        if (user is null)
        {
            return UserNotFound();
        }

        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(MapUser(user)));
    }

    public static async Task<IResult> GetProfile(
        HttpContext httpContext,
        IGetProfileUseCase getProfileUseCase,
        CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return Unauthorized();
        }

        var profile = await getProfileUseCase.ExecuteAsync(discordUserId, cancellationToken);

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
        IUpdateProfileSettingsUseCase updateProfileSettingsUseCase,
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

        var result = await updateProfileSettingsUseCase.ExecuteAsync(discordUserId, patch, cancellationToken);

        switch (result.Status)
        {
            case ProfileSettingsUpdateStatus.InvalidTheme:
                return InvalidInput("Invalid theme value. Allowed values: dark, light, system.");
            case ProfileSettingsUpdateStatus.InvalidLanguage:
                return InvalidInput($"Invalid language code. Allowed values: {LanguageCode.SupportedValues}.");
            case ProfileSettingsUpdateStatus.Success:
                var settings = result.Settings
                    ?? throw new InvalidOperationException("Successful update did not return settings.");

                return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(MapSettings(settings)));
            default:
                throw new ArgumentOutOfRangeException(nameof(result.Status));
        }
    }

    private static IResult Unauthorized()
    {
        return DomainToHttpMapper.ToHttpResult(
            ApiResult<object>.Fail(ApiErrorCode.Unauthorized, "Unauthorized Discord user."));
    }

    private static IResult UserNotFound()
    {
        return DomainToHttpMapper.ToHttpResult(
            ApiResult<object>.Fail(ApiErrorCode.NotFound, "Mobile app user was not found."));
    }

    private static IResult InvalidInput(string message)
    {
        return DomainToHttpMapper.ToHttpResult(
            ApiResult<object>.Fail(ApiErrorCode.InvalidInput, message));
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
