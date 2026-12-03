using System.Security.Cryptography;
using System.Text;
using MelodiasMario.Application.Discovery.Models;
using MelodiasMario.Application.Discovery.Ports;

namespace MelodiasMario.Application.Discovery.Favorites;

/// <summary>Owns cohesive personal favorite reads, idempotent additions and owner-scoped removals.</summary>
/// <param name="repository">The existing canonical favorite store.</param>
/// <param name="codec">Decodes durable provider identities without SDK coupling.</param>
public sealed class FavoriteService(IFavoriteRepository repository, IDiscoveryTrackCodec codec)
{
    private const int PageSize = 10;
    private const string SourceIdentitySeparator = ":";

    /// <summary>Reads count and rows in their original order, optionally clamping Discord pagination to existing pages.</summary>
    public async Task<FavoritePage> GetPageAsync(
        ulong userId,
        int page,
        bool clampPage,
        CancellationToken cancellationToken
    )
    {
        var total = await repository.CountAsync(userId, cancellationToken);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        var selected = clampPage ? Math.Clamp(page, 1, pages) : page;
        var items = await repository.ListAsync(userId, selected, cancellationToken);
        return new FavoritePage(items, selected, pages, total);
    }

    /// <summary>Adds or returns the existing owner/source favorite using the unchanged SHA-256 source key.</summary>
    public Task<FavoriteTrackRecord> AddAsync(ulong userId, DiscoveryTrack track, CancellationToken cancellationToken)
    {
        return repository.AddAsync(
            userId,
            TrackKey(track),
            track.TrackIdentifier,
            track.Title,
            track.Author,
            cancellationToken
        );
    }

    /// <summary>Reads a saved source only within its owner scope before canonical playback is requested.</summary>
    public Task<FavoriteTrackRecord?> GetAsync(ulong userId, long favoriteId, CancellationToken cancellationToken)
    {
        return repository.GetAsync(userId, favoriteId, cancellationToken);
    }

    /// <summary>Finds the owner/source favorite using the existing unique source key.</summary>
    public Task<FavoriteTrackRecord?> FindAsync(ulong userId, DiscoveryTrack track, CancellationToken cancellationToken)
    {
        return repository.FindByTrackKeyAsync(userId, TrackKey(track), cancellationToken);
    }

    /// <summary>Removes a source only when it belongs to the requesting user.</summary>
    public Task<bool> RemoveAsync(ulong userId, long favoriteId, CancellationToken cancellationToken)
    {
        return repository.RemoveAsync(userId, favoriteId, cancellationToken);
    }

    /// <summary>Decodes display metadata while retaining the HTTP boundary's tolerant invalid-source behavior.</summary>
    public DiscoveryTrack? ReadTrack(string trackIdentifier)
    {
        try
        {
            return codec.Decode(trackIdentifier);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Matches the existing bot/mobile source identity independently of playback position.</summary>
    private static string TrackKey(DiscoveryTrack track)
    {
        var source = track.SourceName + SourceIdentitySeparator + track.SourceIdentifier;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
    }
}
