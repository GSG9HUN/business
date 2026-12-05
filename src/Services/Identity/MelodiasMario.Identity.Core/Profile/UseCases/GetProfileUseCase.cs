using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Users;

namespace MelodiasMario.Identity.Core.Profile.UseCases;

/// <summary>
/// Reads the user's identity and creates default settings only if the user exists.
/// </summary>
public sealed class GetProfileUseCase
{
    private readonly IUserRepository _users;
    private readonly IProfileSettingsRepository _settings;

    public GetProfileUseCase(IUserRepository users, IProfileSettingsRepository settings)
    {
        _users = users;
        _settings = settings;
    }

    public async Task<ProfileDetails?> ExecuteAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetUserAsync(discordUserId, cancellationToken);

        if (user is null)
        {
            return null;
        }

        var settings = await _settings.GetOrCreateAsync(discordUserId, cancellationToken);

        return new ProfileDetails(user, settings);
    }
}
