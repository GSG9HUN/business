using MelodiasMario.Discovery.Core.Favorites;
using Npgsql;

namespace MelodiasMario.Discovery.Persistence.Favorites;

/// <summary>Reads favorite revisions and their bounded operation history in one statement.</summary>
public sealed class FavoriteRevisionReader(NpgsqlDataSource dataSource) : IFavoriteRevisionReader
{
    private const int UserIdOrdinal = 0;
    private const int VersionOrdinal = 1;
    private const int OriginsOrdinal = 2;

    /// <summary>Includes users with no previous mutations as empty baselines.</summary>
    public async Task<Dictionary<ulong, (long Version, string?[] Origins)>> ReadAsync(
        ulong[] userIds,
        CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            """
            SELECT requested.user_id,
                   COALESCE(revision.version, 0),
                   COALESCE(revision.origins, ARRAY[]::text[])
            FROM unnest($1::numeric[]) AS requested(user_id)
            LEFT JOIN public.favorite_revisions revision
                ON revision.user_id = requested.user_id
            """
        );

        command.Parameters.AddWithValue(
            userIds.Select(id => (decimal)id).ToArray()
        );

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        var revisions = new Dictionary<ulong, (long Version, string?[] Origins)>();

        while (await reader.ReadAsync(cancellationToken))
        {
            var userId = (ulong)reader.GetDecimal(UserIdOrdinal);
            var version = reader.GetInt64(VersionOrdinal);

            revisions[userId] = (version, reader.GetFieldValue<string?[]>(OriginsOrdinal));
        }

        return revisions;
    }
}
