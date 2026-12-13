namespace MelodiasMario.Identity.Core.Users;

/// <summary>Reads display labels for a bounded set of distinct queue requesters.</summary>
public interface IRequesterNameReader
{
    const int BatchSize = 200;

    Task<IReadOnlyDictionary<ulong, string>> GetNamesAsync(ulong[] userIds, CancellationToken cancellationToken);
}
