using MelodiasMario.Identity.Core.Users.Models;

namespace MelodiasMario.Identity.Core.Users.UseCases;

/// <summary>Runs the GetCurrentUser operation locally or through the Identity owner.</summary>
public interface IGetCurrentUserUseCase
{
    Task<UserProfile?> ExecuteAsync(ulong discordUserId, CancellationToken cancellationToken);
}
