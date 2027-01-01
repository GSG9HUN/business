using System.Text.Json;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using Npgsql;
using NpgsqlTypes;

namespace MelodiasMario.Playback.Persistence.MusicSettings;

/// <summary>Applies the projection using the existing database clock and grant expiry checks.</summary>
public sealed class PremiumGrantRepository(string connectionString) : IPremiumGrantRepository
{
    private const string ApplyGrants = "SELECT apply_playback_grants($1)";

    /// <inheritdoc />
    public async Task ApplyAsync(PremiumGrantSnapshot snapshot, CancellationToken cancellationToken)
    {
        var grants = snapshot.Grants.Select(grant => new { guild = grant.GuildId, expires = grant.Expires });
        var payload = JsonSerializer.Serialize(new
        {
            captured = snapshot.Captured,
            grants
        });
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(ApplyGrants, connection);
        command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Jsonb, Value = payload });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
