using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Core.Favorites.Models;
using Npgsql;

namespace MelodiasMario.Discovery.Persistence.Favorites;

/// <summary>Owner-scoped SQL. Concurrent duplicate saves return the original row and preserve its metadata.</summary>
public sealed class FavoriteRepository(NpgsqlDataSource dataSource, Func<string?>? currentOperation = null) : IFavoriteRepository
{
    private const string Columns = "id, track_identifier, title, author";

    public async Task<int> CountAsync(ulong userId, CancellationToken cancellationToken)
    {
        await using var command = Command("SELECT count(*)::integer FROM public.favorite_track WHERE user_id = $1", userId);
        return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    /// <inheritdoc />
    public async Task<FavoriteTrackRecord> AddAsync(
        ulong userId,
        string trackKey,
        string trackIdentifier,
        string title,
        string author,
        CancellationToken cancellationToken
    )
    {
        await using var command = Command($"""
            WITH origin AS MATERIALIZED (SELECT set_config('melodias.origin_operation_id', $6, true))
            INSERT INTO public.favorite_track(user_id, track_key, track_identifier, title, author)
            SELECT $1, $2, $3, $4, $5 FROM origin
            ON CONFLICT (user_id, track_key) DO UPDATE SET track_key = EXCLUDED.track_key
            RETURNING {Columns}
            """, userId, trackKey, trackIdentifier, title, author, currentOperation?.Invoke() ?? string.Empty);
        return (await ReadAsync(command, cancellationToken)).Single();
    }

    public async Task<IReadOnlyList<FavoriteTrackRecord>> ListAsync(ulong userId, int page, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(page);
        await using var command = Command($"SELECT {Columns} FROM public.favorite_track WHERE user_id = $1 ORDER BY id LIMIT 10 OFFSET $2",
            userId, checked((page - 1) * 10));
        return await ReadAsync(command, cancellationToken);
    }

    public async Task<FavoriteTrackRecord?> GetAsync(ulong userId, long id, CancellationToken cancellationToken)
    {
        await using var command = Command($"SELECT {Columns} FROM public.favorite_track WHERE user_id = $1 AND id = $2", userId, id);
        return (await ReadAsync(command, cancellationToken)).SingleOrDefault();
    }

    public async Task<FavoriteTrackRecord?> FindByTrackKeyAsync(ulong userId, string trackKey, CancellationToken cancellationToken)
    {
        await using var command = Command($"SELECT {Columns} FROM public.favorite_track WHERE user_id = $1 AND track_key = $2", userId, trackKey);
        return (await ReadAsync(command, cancellationToken)).SingleOrDefault();
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(ulong userId, long id, CancellationToken cancellationToken)
    {
        await using var command = Command(
            """
            WITH origin AS MATERIALIZED (SELECT set_config('melodias.origin_operation_id', $3, true))
            DELETE FROM public.favorite_track USING origin WHERE user_id = $1 AND id = $2
            """,
            userId,
            id,
            currentOperation?.Invoke() ?? string.Empty
        );

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private NpgsqlCommand Command(string sql, ulong userId, params object[] values)
    {
        var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue((decimal)userId);
        foreach (var value in values)
        {
            command.Parameters.AddWithValue(value);
        }

        return command;
    }

    private static async Task<List<FavoriteTrackRecord>> ReadAsync(NpgsqlCommand command, CancellationToken ct)
    {
        await using var reader = await command.ExecuteReaderAsync(ct);
        var items = new List<FavoriteTrackRecord>();
        while (await reader.ReadAsync(ct))
        {
            items.Add(new FavoriteTrackRecord(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
        }

        return items;
    }
}
