using MelodiasMario.Identity.Core.Profile.Models;

namespace MelodiasMario.Identity.Core.Profile.UseCases;

/// <summary>Runs the GetProfile operation locally or through the Identity owner.</summary>
public interface IGetProfileUseCase
{
    Task<ProfileDetails?> ExecuteAsync(
        ulong discordUserId,
        CancellationToken cancellationToken);
}
