using System.Security.Cryptography;
using MelodiasMario.Identity.Core.Authentication;
using Microsoft.Extensions.Caching.Memory;

namespace MelodiasMario.Identity.Infrastructure.Authentication;

/// <summary>
/// Stores login tickets for two minutes in the current host.
/// Register as a singleton so concurrent exchanges share the consume lock.
/// </summary>
public sealed class AuthTicketStore : IAuthTicketStore
{
    private readonly IMemoryCache _memoryCache;
    private readonly object _consumeLock = new();

    public AuthTicketStore(IMemoryCache memoryCache)
    {
        _memoryCache = memoryCache;
    }

    public string Create(ulong discordUserId)
    {
        var ticket = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        _memoryCache.Set(GetKey(ticket), discordUserId, TimeSpan.FromMinutes(2));

        return ticket;
    }

    public bool Consume(string ticket, out ulong discordUserId)
    {
        var key = GetKey(ticket);

        lock (_consumeLock)
        {
            if (!_memoryCache.TryGetValue(key, out discordUserId))
            {
                discordUserId = 0;

                return false;
            }

            _memoryCache.Remove(key);

            return true;
        }
    }

    private static string GetKey(string ticket)
    {
        return $"auth-ticket:{ticket}";
    }
}
