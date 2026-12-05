namespace MelodiasMario.Identity.Core.Authentication;

/// <summary>
/// Creates short-lived login tickets and consumes them at most once.
/// </summary>
public interface IAuthTicketStore
{
    string Create(ulong discordUserId);

    bool Consume(string ticket, out ulong discordUserId);
}
