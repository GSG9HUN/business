namespace MelodiasMario.Application.Authentication.Ports;

/// <summary>Stores expiring mobile login tickets.</summary>
public interface IAuthTicketStore
{
    /// <summary>Creates a ticket for the authenticated Discord user.</summary>
    string Create(ulong discordUserId);

    /// <summary>Consumes a ticket and returns its user when present.</summary>
    bool Consume(string ticket, out ulong discordUserId);
}
