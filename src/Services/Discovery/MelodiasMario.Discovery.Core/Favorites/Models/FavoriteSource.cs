using System.Security.Cryptography;
using System.Text;

namespace MelodiasMario.Discovery.Core.Favorites.Models;

/// <summary>Preserves the original case-sensitive source identity independently of playback position.</summary>
public sealed record FavoriteSource(string Source, string Identifier, string Encoded, string Title, string Author)
{
    public string TrackKey()
    {
        ArgumentNullException.ThrowIfNull(Source);
        ArgumentException.ThrowIfNullOrWhiteSpace(Identifier);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Source + ":" + Identifier)));
    }
}
