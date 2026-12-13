-- Use -1 only after source, snapshot and target parity checks.
\ir validate.sql
DO $$
BEGIN
    UPDATE playback_cutover SET activated = true, activated_at = clock_timestamp()
        WHERE version = 1 AND NOT activated AND activated_at IS NULL AND current_database() = 'playback_db';
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Cannot reactivate or overwrite an owner';
    END IF;
END $$;
GRANT SELECT, INSERT, UPDATE, DELETE ON guild_data, guild_bot_status, guild_music_control_settings, guild_music_settings, filter_preset, playback_batches, playback_batch_items, guild_queue_item, guild_playback_state, guild_repeat_list_item, bot_control_commands, playback_streams, playback_outbox TO playback_runtime;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO playback_runtime;
