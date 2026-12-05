\set ON_ERROR_STOP on
-- Run from the private export directory. Target must be newly migrated and offline.
-- Import is all-or-nothing. Reruns against nonempty data fail; use a fresh target.
BEGIN;
SET LOCAL TIME ZONE 'UTC';
SET LOCAL DateStyle TO 'ISO, YMD';

DO $$
BEGIN
    IF current_database() <> 'identity_db' THEN
        RAISE EXCEPTION 'Identity import requires identity_db';
    END IF;
END
$$;

LOCK TABLE guild_data, guild_premium_audit, mobile_app_users, user_guilds,
    mobile_app_sessions, mobile_app_user_settings, guild_language_preferences IN ACCESS EXCLUSIVE MODE;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM identity_schema_migrations WHERE version = 1) THEN
        RAISE EXCEPTION 'Identity baseline is missing';
    END IF;

    IF EXISTS (SELECT 1 FROM guild_data)
        OR EXISTS (SELECT 1 FROM guild_premium_audit)
        OR EXISTS (SELECT 1 FROM mobile_app_users)
        OR EXISTS (SELECT 1 FROM user_guilds)
        OR EXISTS (SELECT 1 FROM mobile_app_sessions)
        OR EXISTS (SELECT 1 FROM mobile_app_user_settings)
        OR EXISTS (SELECT 1 FROM guild_language_preferences) THEN
        RAISE EXCEPTION 'Target is not empty; do not overwrite existing Identity data';
    END IF;
END
$$;

\copy guild_data (guild_id, is_premium, premium_until_utc, updated_at_utc) FROM 'guild_data.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy guild_premium_audit (id, guild_id, changed_by_user_id, old_is_premium, new_is_premium, changed_at_utc, note) FROM 'guild_premium_audit.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy mobile_app_users (discord_user_id, username, global_name, avatar_hash, created_at_utc, last_login_at_utc) FROM 'mobile_app_users.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy user_guilds (discord_user_id, guild_id, name, icon_hash, permissions, is_owner, last_seen_at_utc) FROM 'user_guilds.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy mobile_app_sessions (session_id, discord_user_id, refresh_token_hash, created_at_utc, last_refreshed_at_utc, refresh_token_expires_at_utc, revoked_at_utc) FROM 'mobile_app_sessions.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy mobile_app_user_settings (discord_user_id, language_code, theme, haptic_feedback_enabled, sound_effects_enabled, telemetry_enabled, updated_at_utc) FROM 'mobile_app_user_settings.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')

-- Preserve the identity sequence above the largest imported audit ID.
SELECT setval(
    pg_get_serial_sequence('guild_premium_audit', 'id'),
    GREATEST(COALESCE((SELECT max(id) FROM guild_premium_audit), 1), 1),
    EXISTS (SELECT 1 FROM guild_premium_audit)
);

COMMIT;
