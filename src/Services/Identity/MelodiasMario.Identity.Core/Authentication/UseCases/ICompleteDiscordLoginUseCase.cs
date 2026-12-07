namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>Runs the CompleteDiscordLogin operation locally or through the Identity owner.</summary>
public interface ICompleteDiscordLoginUseCase
{
    Task<string?> ExecuteAsync(
        string code,
        string state,
        CancellationToken cancellationToken);
}
