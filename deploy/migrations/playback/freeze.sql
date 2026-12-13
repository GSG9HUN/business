-- Run with -1 after stopping the bot, gateway and any other legacy writers.
SET LOCAL lock_timeout = '10s';
CREATE TEMP TABLE cutover_roles(role_name name PRIMARY KEY) ON COMMIT DROP;
INSERT INTO cutover_roles VALUES (:'bot_role'), (:'gateway_role');
DO $$
BEGIN
    IF EXISTS (SELECT FROM pg_roles WHERE rolname = 'playback_runtime'
            AND has_database_privilege(oid, current_database(), 'CONNECT')) THEN
        RAISE EXCEPTION 'Isolate playback_runtime from the source database first';
    END IF;
    IF current_database() = 'playback_db' OR to_regclass('public.playback_cutover') IS NOT NULL
        OR EXISTS (SELECT FROM cutover_roles c LEFT JOIN pg_roles r ON r.rolname = c.role_name
            WHERE r.oid IS NULL OR r.rolsuper OR r.rolcreaterole OR r.rolcreatedb OR r.rolname = current_user)
        OR EXISTS (SELECT FROM pg_stat_activity WHERE datname = current_database() AND usename IN (SELECT role_name FROM cutover_roles)) THEN
        RAISE EXCEPTION 'Source must have separate, stopped, non-owner runtime roles';
    END IF;
END $$;

LOCK TABLE guild_data, guild_bot_status, guild_music_control_settings, guild_music_settings, filter_preset, playback_batches, playback_batch_items, guild_queue_item, guild_playback_state, guild_repeat_list_item, bot_control_commands, playback_streams, playback_outbox IN ACCESS EXCLUSIVE MODE;
\ir validate.sql
REVOKE ALL ON guild_data, guild_bot_status, guild_music_control_settings, guild_music_settings, filter_preset, playback_batches, playback_batch_items, guild_queue_item, guild_playback_state, guild_repeat_list_item, bot_control_commands, playback_streams, playback_outbox FROM :"bot_role", :"gateway_role", PUBLIC;

-- The gateway may still apply its Identity membership projection in the legacy database.
GRANT SELECT(guild_id, is_premium, premium_until_utc), INSERT(guild_id, is_premium, premium_until_utc),
    UPDATE(is_premium, premium_until_utc) ON guild_data TO :"gateway_role";
DO $$
DECLARE
    t text;
    actor name;
BEGIN
    FOR actor IN SELECT role_name FROM cutover_roles LOOP
        FOREACH t IN ARRAY ARRAY['guild_bot_status', 'guild_music_control_settings', 'guild_music_settings', 'filter_preset', 'playback_batches', 'playback_batch_items', 'guild_queue_item', 'guild_playback_state', 'guild_repeat_list_item', 'bot_control_commands', 'playback_streams', 'playback_outbox'] LOOP
            IF has_any_column_privilege(actor, t, 'SELECT,INSERT,UPDATE,REFERENCES')
                OR has_table_privilege(actor, t, 'DELETE,TRUNCATE,TRIGGER') THEN
                RAISE EXCEPTION 'Residual source grants on % for %', t, actor;
            END IF;
        END LOOP;
        FOREACH t IN ARRAY ARRAY['preferred_text_channel_id','preferred_voice_channel_id','is_twenty_four_seven_enabled'] LOOP
            IF has_column_privilege(actor, 'guild_data', t, 'SELECT,INSERT,UPDATE')
                OR has_table_privilege(actor, 'guild_data', 'DELETE,TRUNCATE') THEN
                RAISE EXCEPTION 'Residual source guild grants for %', actor;
            END IF;
        END LOOP;
    END LOOP;
END $$;
CREATE TABLE playback_frozen (frozen_at timestamptz NOT NULL DEFAULT clock_timestamp());
INSERT INTO playback_frozen DEFAULT VALUES;
