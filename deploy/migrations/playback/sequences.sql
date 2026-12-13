\copy (SELECT last_value, is_called FROM public.playback_batches_id_seq) TO 'playback_batches.seq' WITH (FORMAT csv)
\copy (SELECT last_value, is_called FROM public.playback_batch_items_id_seq) TO 'playback_batch_items.seq' WITH (FORMAT csv)
\copy (SELECT last_value, is_called FROM public."GuildQueueItems_Id_seq") TO 'guild_queue_item.seq' WITH (FORMAT csv)
\copy (SELECT last_value, is_called FROM public.guild_repeat_list_item_id_seq) TO 'guild_repeat_list_item.seq' WITH (FORMAT csv)
