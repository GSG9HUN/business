SET LOCAL TIME ZONE 'UTC';
DO $$
BEGIN
    IF current_database() <> 'playback_db' OR NOT EXISTS (SELECT FROM playback_cutover WHERE NOT activated AND activated_at IS NULL)
        OR EXISTS (SELECT FROM guild_data) THEN
        RAISE EXCEPTION 'Import requires a fresh Playback owner';
    END IF;
END $$;
\copy public.guild_data (guild_id, updated_at_utc, is_twenty_four_seven_enabled, preferred_text_channel_id, preferred_voice_channel_id) FROM 'guild_data.csv' WITH (FORMAT csv)
\copy public.guild_bot_status (guild_id, connected_voice_channel_name, connected_voice_user_count, updated_at_utc) FROM 'guild_bot_status.csv' WITH (FORMAT csv)
\copy public.guild_music_control_settings (guild_id, vote_skip_enabled, dj_role_id) FROM 'guild_music_control_settings.csv' WITH (FORMAT csv)
\copy public.guild_music_settings (guild_id, autoplay_enabled) FROM 'guild_music_settings.csv' WITH (FORMAT csv)
\copy public.filter_preset (guild_id, name, schema_version, definition, updated_by, updated_at_utc) FROM 'filter_preset.csv' WITH (FORMAT csv)
\copy public.playback_batches (id, guild_id, created_at_utc, completed_at_utc) FROM 'playback_batches.csv' WITH (FORMAT csv)
\copy public.playback_batch_items (id, batch_id, "position", track_identifier, source_query, source_search_mode, requested_by, added_at_utc, enqueue_group_id, is_removed, requested_by_display_name) FROM 'playback_batch_items.csv' WITH (FORMAT csv)
\copy public.guild_queue_item (id, guild_id, "position", track_identifier, state, added_at_utc, played_at_utc, skipped_at_utc, requested_by, source_query, source_search_mode, playback_operation_id, start_previous_operation_id, start_previous_state, playback_node_address, playback_node_session_id, playback_transport_confirmed, batch_id, batch_item_id, batch_position, enqueue_group_id, requested_by_display_name) FROM 'guild_queue_item.csv' WITH (FORMAT csv)
\copy public.guild_playback_state (guild_id, is_repeating, is_repeating_list, current_track_identifier, updated_at_utc, queue_item_id, is_paused, position_seconds, position_updated_at_utc, active_batch_id, volume_percent, audio_effects_json, skip_vote_count, skip_votes_required, skip_votes_updated_at_utc) FROM 'guild_playback_state.csv' WITH (FORMAT csv)
\copy public.guild_repeat_list_item (id, guild_id, "position", track_identifier, added_at_utc) FROM 'guild_repeat_list_item.csv' WITH (FORMAT csv)
\copy public.bot_control_commands (command_id, guild_id, type, user_id, status, claimed_at_utc, completed_at_utc, created_at_utc, error_message, payload_json, result_json, playlist_saved_count) FROM 'bot_control_commands.csv' WITH (FORMAT csv)
\copy public.playback_streams (guild_id, version) FROM 'playback_streams.csv' WITH (FORMAT csv)
\copy public.playback_outbox (guild_id, version, event_id, channel, event_name, command_json) FROM 'playback_outbox.csv' WITH (FORMAT csv)
\ir validate.sql
CREATE TEMP TABLE seq_input(last_value bigint, called boolean) ON COMMIT DROP;
TRUNCATE seq_input;
\copy seq_input FROM 'playback_batches.seq' WITH (FORMAT csv)
SELECT setval(pg_get_serial_sequence('playback_batches', 'id'),
    GREATEST(last_value, (SELECT max(id) FROM playback_batches)), called OR EXISTS (SELECT FROM playback_batches)) FROM seq_input;
TRUNCATE seq_input;
\copy seq_input FROM 'playback_batch_items.seq' WITH (FORMAT csv)
SELECT setval(pg_get_serial_sequence('playback_batch_items', 'id'),
    GREATEST(last_value, (SELECT max(id) FROM playback_batch_items)), called OR EXISTS (SELECT FROM playback_batch_items)) FROM seq_input;
TRUNCATE seq_input;
\copy seq_input FROM 'guild_queue_item.seq' WITH (FORMAT csv)
SELECT setval(pg_get_serial_sequence('guild_queue_item', 'id'),
    GREATEST(last_value, (SELECT max(id) FROM guild_queue_item)), called OR EXISTS (SELECT FROM guild_queue_item)) FROM seq_input;
TRUNCATE seq_input;
\copy seq_input FROM 'guild_repeat_list_item.seq' WITH (FORMAT csv)
SELECT setval(pg_get_serial_sequence('guild_repeat_list_item', 'id'),
    GREATEST(last_value, (SELECT max(id) FROM guild_repeat_list_item)), called OR EXISTS (SELECT FROM guild_repeat_list_item)) FROM seq_input;
