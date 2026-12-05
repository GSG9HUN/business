using MelodiasMario.Identity.Core.Users.Models;

namespace MelodiasMario.Identity.Core.Users.UseCases;

/// <summary>
/// Reads the authenticated user's stored identity without creating settings.
/// </summary>
public sealed class GetCurrentUserUseCase
{
    private readonly IUserRepository _repository;

    public GetCurrentUserUseCase(IUserRepository repository)
    {
        _repository = repository;
    }

    public Task<UserProfile?> ExecuteAsync(ulong discordUserId, CancellationToken cancellationToken)
    {
        return _repository.GetUserAsync(discordUserId, cancellationToken);
    }
}
