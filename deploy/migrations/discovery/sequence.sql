-- Last consumed or reserved ID, including gaps caused by conflicts and deleted rows.
CREATE TEMP VIEW watermark AS
    SELECT CASE WHEN is_called THEN last_value ELSE last_value - 1 END AS high_id
    FROM public.favorite_track_id_seq;
\ir check-sequence.sql
