using MelodiasMario.Identity.Core.Authentication.Models;

namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>Runs the ExchangeAuthTicket operation locally or through the Identity owner.</summary>
public interface IExchangeAuthTicketUseCase
{
    Task<AuthSession?> ExecuteAsync(string ticket, CancellationToken cancellationToken);
}
