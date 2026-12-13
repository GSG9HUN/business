DO $$
BEGIN
    IF EXISTS (SELECT FROM bot_control_commands WHERE status NOT IN (2,3)) THEN
        RAISE EXCEPTION 'Drain pending work and reconcile started commands with their remote owners first';
    END IF;
    IF EXISTS (SELECT FROM guild_queue_item q
        LEFT JOIN playback_batches b ON b.id = q.batch_id
        LEFT JOIN playback_batch_items i ON i.id = q.batch_item_id
        WHERE q.state NOT BETWEEN 0 AND 4
            OR (q.state = 4 AND (q.playback_operation_id IS NULL OR q.playback_operation_id = '00000000-0000-0000-0000-000000000000'))
            OR (q.batch_id IS NOT NULL AND b.guild_id IS DISTINCT FROM q.guild_id)
            OR (q.batch_item_id IS NOT NULL AND (i.id IS NULL OR i.batch_id IS DISTINCT FROM q.batch_id)))
        OR EXISTS (SELECT FROM guild_playback_state s
            LEFT JOIN guild_queue_item q ON q.id = s.queue_item_id
            LEFT JOIN playback_batches b ON b.id = s.active_batch_id
            WHERE (s.queue_item_id IS NOT NULL AND q.guild_id IS DISTINCT FROM s.guild_id)
               OR (s.active_batch_id IS NOT NULL AND b.guild_id IS DISTINCT FROM s.guild_id))
        OR EXISTS (SELECT FROM playback_streams s LEFT JOIN playback_outbox o USING (guild_id)
            GROUP BY s.guild_id, s.version HAVING max(o.version) IS DISTINCT FROM s.version
                OR count(*) <> s.version - min(o.version) + 1) THEN
        RAISE EXCEPTION 'Playback batch, occurrence, attempt or stream mismatch';
    END IF;
END $$;
