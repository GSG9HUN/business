using MelodiasMario.Identity.Core.Authentication.Models;

namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>Runs the RefreshSession operation locally or through the Identity owner.</summary>
public interface IRefreshSessionUseCase
{
    Task<AuthSession?> ExecuteAsync(string refreshToken, CancellationToken cancellationToken);
}
