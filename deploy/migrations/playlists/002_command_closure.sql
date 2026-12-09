-- Apply before enabling remote command recovery. Closed IDs reject delayed deliveries.
BEGIN;
DO $$
BEGIN
    IF current_database() <> 'playlist_db' OR (SELECT max(version) FROM playlist_schema_migrations) IS DISTINCT FROM 1 THEN
        RAISE EXCEPTION 'Expected playlist_db schema version 1';
    END IF;
END $$;
CREATE TABLE playlist_closed_commands (
    guild_id numeric(20,0) NOT NULL,
    command_id text NOT NULL,
    PRIMARY KEY (guild_id, command_id)
);
INSERT INTO playlist_schema_migrations(version) VALUES (2);
COMMIT;
