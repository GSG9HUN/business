using DC_bot.Interface.Service.Persistence.Models.Discovery;

namespace DC_bot.Interface.Service.Persistence.Discovery;

/// <summary>Stores personal favorites with owner-scoped reads and mutations.</summary>
public interface IFavoriteRepository
{

    /// <summary>Counts saved items within the requesting owner scope.</summary>
    Task<int> CountAsync(ulong userId, CancellationToken cancellationToken = default);

    /// <summary>Adds or returns the existing favorite for the user's source identity.</summary>
    Task<FavoriteTrackRecord> AddAsync(
        ulong userId,
        string trackKey,
        string trackIdentifier,
        string title,
        string author,
        CancellationToken cancellationToken = default);

    /// <summary>Lists a bounded page of personal favorites in stable identifier order.</summary>
    Task<IReadOnlyList<FavoriteTrackRecord>> ListAsync(ulong userId, int page, CancellationToken cancellationToken = default);

    /// <summary>Gets a favorite only when it belongs to the requesting user.</summary>
    Task<FavoriteTrackRecord?> GetAsync(ulong userId, long id, CancellationToken cancellationToken = default);

    /// <summary>Finds a personal favorite by its stable source identity using the owner/source index.</summary>
    Task<FavoriteTrackRecord?> FindByTrackKeyAsync(
        ulong userId,
        string trackKey,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a favorite only when it belongs to the requesting user.</summary>
    Task<bool> RemoveAsync(ulong userId, long id, CancellationToken cancellationToken = default);
}
