DO $$
DECLARE
    expected bigint := (SELECT high_id FROM incoming_manifest);
BEGIN
    IF NOT (SELECT same FROM matches_incoming) OR (SELECT high_id FROM watermark) > expected THEN
        RAISE EXCEPTION 'Discovery parity mismatch or sequence regression';
    END IF;
    -- ALTER SEQUENCE RESTART participates in rollback, unlike setval.
    EXECUTE format('ALTER SEQUENCE public.favorite_track_id_seq RESTART WITH %s', expected + 1);
    IF (SELECT high_id FROM watermark) <> expected THEN
        RAISE EXCEPTION 'Unexpected favorite sequence watermark';
    END IF;
END $$;
