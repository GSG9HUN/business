using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence.Messaging;

/// <summary>Reads head and records in one statement, even when retention advances concurrently.</summary>
public sealed class PlaylistOutboxRepository(PlaylistDbContext db) : IPlaylistEventReader
{
    private const int HeadOrdinal = 0;
    private const int VersionOrdinal = 1;
    private const int PlaylistIdOrdinal = 2;
    private const int EventNameOrdinal = 3;
    private const int OriginOperationIdOrdinal = 4;
    private const string GuildParameter = "guild";
    private const string AfterParameter = "after";
    private const string SizeParameter = "size";
    private const int PageSize = 64;

    /// <inheritdoc />
    async Task<(long Head, IReadOnlyList<PlaylistChange> Events)> IPlaylistEventReader.ReadAsync(
        ulong guildId,
        long? after,
        CancellationToken cancellationToken
    )
    {
        var page = await ReadAsync(guildId, after, cancellationToken);
        var changes = page.Events.Select(entry => new PlaylistChange(
            entry.Version,
            entry.PlaylistId,
            entry.EventName,
            entry.OriginOperationId
        ))
            .ToArray();

        return (page.Head, changes);
    }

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
                SELECT h.version, e.version, e.playlist_id, e.event_name, e.origin_operation_id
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

            Bind(GuildParameter, (decimal)guildId);
            Bind(AfterParameter, after ?? long.MaxValue);
            Bind(SizeParameter, PageSize);
            long head = 0;
            var events = new List<PlaylistOutboxEntry>();
            await using var reader = await cmd.ExecuteReaderAsync(ct);

            while (await reader.ReadAsync(ct))
            {
                head = reader.GetInt64(HeadOrdinal);

                if (!reader.IsDBNull(VersionOrdinal))
                {
                    events.Add(new PlaylistOutboxEntry(
                        Version: reader.GetInt64(VersionOrdinal),
                        PlaylistId: reader.GetInt64(PlaylistIdOrdinal),
                        EventName: reader.GetString(EventNameOrdinal),
                        OriginOperationId: reader.IsDBNull(OriginOperationIdOrdinal) ? null : reader.GetString(OriginOperationIdOrdinal)
                    ));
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
