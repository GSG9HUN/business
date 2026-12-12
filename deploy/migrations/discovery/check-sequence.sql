DO $$
BEGIN
    IF pg_get_serial_sequence('public.favorite_track', 'id')::regclass
        IS DISTINCT FROM 'public.favorite_track_id_seq'::regclass
        OR NOT EXISTS (SELECT FROM pg_sequence WHERE seqrelid = 'public.favorite_track_id_seq'::regclass
            AND seqincrement = 1 AND seqmin = 1 AND NOT seqcycle) THEN
        RAISE EXCEPTION 'Unexpected favorite identity sequence';
    END IF;
END $$;
