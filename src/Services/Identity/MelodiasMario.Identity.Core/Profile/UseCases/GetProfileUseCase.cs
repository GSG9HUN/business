using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Users;

namespace MelodiasMario.Identity.Core.Profile.UseCases;

/// <summary>
/// Reads the user's identity and creates default settings only if the user exists.
/// </summary>
public sealed class GetProfileUseCase : IGetProfileUseCase
{
    private readonly IUserRepository _userRepository;
    private readonly IProfileSettingsRepository _profileSettingsRepository;

    public GetProfileUseCase(IUserRepository userRepository, IProfileSettingsRepository profileSettingsRepository)
    {
        _userRepository = userRepository;
        _profileSettingsRepository = profileSettingsRepository;
    }

    public async Task<ProfileDetails?> ExecuteAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetUserAsync(discordUserId, cancellationToken);

        if (user is null)
        {
            return null;
        }

        var settings = await _profileSettingsRepository.GetOrCreateAsync(discordUserId, cancellationToken);

        return new ProfileDetails(user, settings);
    }
}
