\set ON_ERROR_STOP on
-- Run from a private export directory against a restored, frozen snapshot.
-- The CSV files contain private identity/session data. Never commit or upload them to CI artifacts.
BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY;
SET LOCAL TIME ZONE 'UTC';
SET LOCAL DateStyle TO 'ISO, YMD';

DO $$
BEGIN
    IF current_database() NOT IN ('dc_bot', 'identity_db') THEN
        RAISE EXCEPTION 'Unexpected database for Identity export';
    END IF;
END
$$;

\copy (SELECT guild_id, is_premium, premium_until_utc, updated_at_utc FROM guild_data ORDER BY guild_id) TO 'guild_data.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy (SELECT id, guild_id, changed_by_user_id, old_is_premium, new_is_premium, changed_at_utc, note FROM guild_premium_audit ORDER BY id) TO 'guild_premium_audit.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy (SELECT discord_user_id, username, global_name, avatar_hash, created_at_utc, last_login_at_utc FROM mobile_app_users ORDER BY discord_user_id) TO 'mobile_app_users.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy (SELECT discord_user_id, guild_id, name, icon_hash, permissions, is_owner, last_seen_at_utc FROM user_guilds ORDER BY discord_user_id, guild_id) TO 'user_guilds.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy (SELECT session_id, discord_user_id, refresh_token_hash, created_at_utc, last_refreshed_at_utc, refresh_token_expires_at_utc, revoked_at_utc FROM mobile_app_sessions ORDER BY session_id) TO 'mobile_app_sessions.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy (SELECT discord_user_id, language_code, theme, haptic_feedback_enabled, sound_effects_enabled, telemetry_enabled, updated_at_utc FROM mobile_app_user_settings ORDER BY discord_user_id) TO 'mobile_app_user_settings.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')

COMMIT;
