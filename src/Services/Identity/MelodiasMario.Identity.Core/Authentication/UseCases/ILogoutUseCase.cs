namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>Runs the Logout operation locally or through the Identity owner.</summary>
public interface ILogoutUseCase
{
    Task ExecuteAsync(string refreshToken, CancellationToken cancellationToken);
}
