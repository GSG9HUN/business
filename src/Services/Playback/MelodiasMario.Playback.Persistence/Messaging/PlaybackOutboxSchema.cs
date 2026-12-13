namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>Immutable DDL for the shared database transition and PostgreSQL test fixtures.</summary>
public static class PlaybackOutboxSchema
{
    public const string CreateV1 = """
        CREATE TABLE playback_streams (
            guild_id numeric(20,0) PRIMARY KEY,
            version bigint NOT NULL CHECK (version > 0)
        );
        CREATE TABLE playback_outbox (
            guild_id numeric(20,0) NOT NULL REFERENCES playback_streams(guild_id),
            version bigint NOT NULL,
            event_id uuid NOT NULL UNIQUE,
            channel text NOT NULL,
            event_name text NOT NULL,
            command_json text,
            PRIMARY KEY (guild_id, version)
        );
        """;
}
