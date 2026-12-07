namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>Runs the StartDiscordLogin operation locally or through the Identity owner.</summary>
public interface IStartDiscordLoginUseCase
{
    Task<string> ExecuteAsync(CancellationToken cancellationToken);
}
