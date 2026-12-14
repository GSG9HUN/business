using Npgsql;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class PremiumProjectionTests(PlaybackDatabaseFixture database) : IClassFixture<PlaybackDatabaseFixture>
{
    [Fact]
    public async Task RuntimeCapsPremiumAndRejectsStaleUpdatesWithoutChangingVoiceSettings()
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var grant = new NpgsqlCommand("""
            INSERT INTO guild_data(guild_id, preferred_voice_channel_id) VALUES (42, 72);
            SELECT apply_playback_grants(jsonb_build_object('captured', now(), 'grants',
                jsonb_build_array(jsonb_build_object('guild', 42, 'expires', now() + interval '1 day'))));
            """, connection);
        await grant.ExecuteNonQueryAsync();

        await using var stale = new NpgsqlCommand("""
            SELECT apply_playback_grants(jsonb_build_object('captured', now() - interval '2 minutes', 'grants', '[]'::jsonb));
            """, connection);
        var rejected = await Assert.ThrowsAsync<PostgresException>(() => stale.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.RaiseException, rejected.SqlState);

        await using var state = new NpgsqlCommand("""
            SELECT is_premium AND premium_until_utc > now() AND premium_until_utc <= now() + interval '60 seconds'
                AND preferred_voice_channel_id = 72 FROM guild_data WHERE guild_id = 42
            """, connection);
        Assert.True(Assert.IsType<bool>(await state.ExecuteScalarAsync()));
    }
}
