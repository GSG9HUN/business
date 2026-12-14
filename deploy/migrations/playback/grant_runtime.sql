-- The version is recorded only after the runtime grants succeed.
DO $$
BEGIN
    IF current_database() <> 'playback_db' OR current_user = 'playback_runtime'
        OR EXISTS (TABLE public.playback_schema_migrations) THEN
        RAISE EXCEPTION 'Apply as the Playback schema owner after 001_initial_schema';
    END IF;
END $$;
GRANT SELECT, INSERT, UPDATE, DELETE ON guild_data, guild_bot_status, guild_music_control_settings, guild_music_settings, filter_preset, playback_batches, playback_batch_items, guild_queue_item, guild_playback_state, bot_control_commands, playback_streams, playback_outbox TO playback_runtime;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO playback_runtime;
INSERT INTO public.playback_schema_migrations(version) VALUES (1);
