using Npgsql;

namespace MelodiasMario.Discovery.Persistence.Favorites;

public sealed class FavoriteRevisionReader(NpgsqlDataSource dataSource)
{
    public async Task<Dictionary<ulong, long>> ReadAsync(
        ulong[] userIds,
        CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            """
            SELECT requested.user_id,
                   COALESCE(revision.version, 0)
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

        var revisions = new Dictionary<ulong, long>();

        while (await reader.ReadAsync(cancellationToken))
        {
            var userId = (ulong)reader.GetDecimal(0);
            var version = reader.GetInt64(1);

            revisions[userId] = version;
        }

        return revisions;
    }
}
