using MelodiasMario.Identity.Core.Users.Models;

namespace MelodiasMario.Identity.Core.Users.UseCases;

/// <summary>
/// Reads the authenticated user's stored identity without creating settings.
/// </summary>
public sealed class GetCurrentUserUseCase : IGetCurrentUserUseCase
{
    private readonly IUserRepository _userRepository;

    public GetCurrentUserUseCase(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public Task<UserProfile?> ExecuteAsync(ulong discordUserId, CancellationToken cancellationToken)
    {
        return _userRepository.GetUserAsync(discordUserId, cancellationToken);
    }
}
