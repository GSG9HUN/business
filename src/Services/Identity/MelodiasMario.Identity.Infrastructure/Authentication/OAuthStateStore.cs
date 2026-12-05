using System.Security.Cryptography;
using MelodiasMario.Identity.Core.Authentication;
using Microsoft.Extensions.Caching.Memory;

namespace MelodiasMario.Identity.Infrastructure.Authentication;

/// <summary>
/// Stores OAuth state for five minutes in the current host.
/// Register as a singleton so concurrent callbacks share the consume lock.
/// </summary>
public sealed class OAuthStateStore : IOAuthStateStore
{
    private readonly IMemoryCache _memoryCache;
    private readonly object _consumeLock = new();

    public OAuthStateStore(IMemoryCache memoryCache)
    {
        _memoryCache = memoryCache;
    }

    public string Create()
    {
        var state = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        _memoryCache.Set(GetKey(state), true, TimeSpan.FromMinutes(5));

        return state;
    }

    public bool Consume(string state)
    {
        var key = GetKey(state);

        lock (_consumeLock)
        {
            if (!_memoryCache.TryGetValue(key, out _))
            {
                return false;
            }

            _memoryCache.Remove(key);

            return true;
        }
    }

    private static string GetKey(string state)
    {
        return $"oauth-state:{state}";
    }
}
