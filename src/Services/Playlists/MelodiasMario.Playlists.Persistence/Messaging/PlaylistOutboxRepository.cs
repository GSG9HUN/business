using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence.Messaging;

/// <summary>Reads head and records in one statement, even when retention advances concurrently.</summary>
public sealed class PlaylistOutboxRepository(PlaylistDbContext db)
{
    private const int PageSize = 64;

    /// <summary>
    /// Reads the head version and a list of playlist outbox entries for a specific guild, optionally filtering by a version threshold.
    /// </summary>
    /// <param name="guildId">The ID of the guild.</param>
    /// <param name="after">The version threshold to filter events after.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A tuple containing the head version and a list of playlist outbox entries.</returns>
    public async Task<(long Head, List<PlaylistOutboxEntry> Events)> ReadAsync(ulong guildId, long? after, CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using var cmd = db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = """
                SELECT h.version, e.version, e.playlist_id, e.event_name
                FROM public.playlist_event_heads h
                LEFT JOIN public.playlist_outbox e
                  ON e.guild_id = h.guild_id AND e.version > @after
                WHERE h.guild_id = @guild
                ORDER BY e.version LIMIT @size
                """;

            void Bind(string name, object value)
            {
                var parameter = cmd.CreateParameter();
                parameter.ParameterName = name;
                parameter.Value = value;
                cmd.Parameters.Add(parameter);
            }

            Bind("guild", (decimal)guildId);
            Bind("after", after ?? long.MaxValue);
            Bind("size", PageSize);
            long head = 0;
            var events = new List<PlaylistOutboxEntry>();
            await using var reader = await cmd.ExecuteReaderAsync(ct);

            while (await reader.ReadAsync(ct))
            {
                head = reader.GetInt64(0);
                if (!reader.IsDBNull(1))
                {
                    events.Add(new(reader.GetInt64(1), reader.GetInt64(2), reader.GetString(3)));
                }
            }
            return (head, events);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
