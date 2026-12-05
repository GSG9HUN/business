\set ON_ERROR_STOP on
-- Import a reviewed CSV with columns guild_id,language_code from the backed-up preference files.
-- Unknown guild IDs and unsupported values abort the transaction. No live cache or writer is touched.
BEGIN;

DO $$
BEGIN
    IF current_database() <> 'identity_db' THEN
        RAISE EXCEPTION 'Guild language import requires identity_db';
    END IF;
END
$$;

LOCK TABLE guild_language_preferences IN ACCESS EXCLUSIVE MODE;

CREATE TEMP TABLE guild_language_import (
    guild_id numeric(20,0) PRIMARY KEY,
    language_code varchar(10) NOT NULL CHECK (language_code IN ('en', 'hu'))
) ON COMMIT DROP;

\copy guild_language_import (guild_id, language_code) FROM 'guild_language_preferences.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')

-- Retain the timestamp when an identical import is replayed.
INSERT INTO guild_language_preferences (guild_id, language_code)
SELECT guild_id, language_code FROM guild_language_import
ON CONFLICT (guild_id) DO UPDATE SET
    language_code = EXCLUDED.language_code,
    updated_at_utc = now()
WHERE guild_language_preferences.language_code IS DISTINCT FROM EXCLUDED.language_code;

COMMIT;
