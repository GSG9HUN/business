INSERT INTO guild_data(guild_id, is_premium, is_twenty_four_seven_enabled, preferred_voice_channel_id)
VALUES (42,false,true,72),(43,false,false,NULL);
INSERT INTO guild_music_control_settings VALUES (42,true,333);
INSERT INTO guild_music_settings VALUES (42,true);
INSERT INTO guild_bot_status VALUES (42,'Listening',3,now());
INSERT INTO filter_preset VALUES (42,'test',1,'{}',19,now());
INSERT INTO playback_batches(id,guild_id,created_at_utc) VALUES (10,42,now());
INSERT INTO playback_batch_items(id,batch_id,position,track_identifier,added_at_utc) VALUES (11,10,1,'track',now());
INSERT INTO guild_queue_item(id,guild_id,position,track_identifier,state,playback_operation_id,batch_id,batch_item_id)
VALUES (12,42,1,'track',1,gen_random_uuid(),10,11);
INSERT INTO guild_queue_item(id,guild_id,position,track_identifier,state,playback_operation_id,playback_node_address,playback_node_session_id)
VALUES (13,43,1,'pending',4,gen_random_uuid(),'http://node','old-session');
INSERT INTO guild_playback_state(guild_id,queue_item_id,active_batch_id,current_track_identifier,position_seconds,volume_percent,audio_effects_json)
VALUES (42,12,10,'track',29,80,'{}');
INSERT INTO guild_repeat_list_item(guild_id,position,track_identifier) VALUES (42,1,'track');
INSERT INTO bot_control_commands(command_id,guild_id,type,user_id,status,created_at_utc,completed_at_utc,result_json)
VALUES ('history',42,'pause',19,2,now(),now(),'{}'),('in-flight',42,'skip',19,1,now(),NULL,NULL);
INSERT INTO playback_streams VALUES (42,1);
INSERT INTO playback_outbox VALUES (42,1,gen_random_uuid(),'queue_updates','changed',NULL);
SELECT setval(pg_get_serial_sequence('guild_queue_item','id'), 900);
