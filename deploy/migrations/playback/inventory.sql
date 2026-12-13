-- Save these reports before quiescing and again after the drain. Never export command payloads to logs.
SELECT command_id, guild_id, type, status, claimed_at_utc, playlist_saved_count
FROM bot_control_commands WHERE status IN (0,1) ORDER BY created_at_utc, command_id;
SELECT guild_id, id, state, playback_operation_id, start_previous_state, start_previous_operation_id,
       playback_node_address, playback_node_session_id, playback_transport_confirmed
FROM guild_queue_item WHERE state IN (1,4) OR start_previous_state IS NOT NULL ORDER BY guild_id, id;
