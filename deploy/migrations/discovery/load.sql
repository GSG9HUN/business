-- Both directions use the same validated staging shape. No runtime sequence is consumed.
CREATE TEMP TABLE incoming_favorites (
    id bigint PRIMARY KEY CHECK (id > 0),
    user_id numeric(20,0) NOT NULL CHECK (user_id BETWEEN 1 AND 18446744073709551615),
    track_key varchar(64) NOT NULL CHECK (track_key ~ '^[0-9A-F]{64}$'),
    track_identifier text NOT NULL CHECK (length(track_identifier) > 0),
    title text NOT NULL, author text NOT NULL, added_at_utc timestamptz NOT NULL,
    UNIQUE (user_id, track_key)
) ON COMMIT DROP;
CREATE TEMP TABLE incoming_picker (
    user_id numeric(20,0) PRIMARY KEY CHECK (user_id BETWEEN 1 AND 18446744073709551615),
    search_picker_enabled boolean NOT NULL
) ON COMMIT DROP;
CREATE TEMP TABLE incoming_manifest (
    transfer_id uuid NOT NULL, source_database text NOT NULL, reverse boolean NOT NULL,
    favorites bigint NOT NULL, picker bigint NOT NULL,
    high_id bigint NOT NULL CHECK (high_id BETWEEN 0 AND 9223372036854775806)
) ON COMMIT DROP;
\copy incoming_favorites FROM 'favorites.csv' WITH (FORMAT csv, ENCODING 'UTF8')
\copy incoming_picker FROM 'picker.csv' WITH (FORMAT csv, ENCODING 'UTF8')
\copy incoming_manifest FROM 'manifest.csv' WITH (FORMAT csv, ENCODING 'UTF8')

DO $$
BEGIN
    IF (SELECT count(*) FROM incoming_manifest) <> 1 OR NOT EXISTS (
        SELECT FROM incoming_manifest WHERE favorites = (SELECT count(*) FROM incoming_favorites)
        AND picker = (SELECT count(*) FROM incoming_picker)
        AND high_id >= coalesce((SELECT max(id) FROM incoming_favorites), 0)
    ) THEN
        RAISE EXCEPTION 'Invalid Discovery manifest, row counts or sequence';
    END IF;
END $$;

LOCK TABLE public.favorite_track, public.user_music_settings IN ACCESS EXCLUSIVE MODE;
\ir sequence.sql
CREATE TEMP VIEW live_favorites AS
    SELECT id,user_id,track_key,track_identifier,title,author,added_at_utc FROM public.favorite_track;
CREATE TEMP VIEW live_picker AS SELECT user_id,search_picker_enabled FROM public.user_music_settings;
CREATE TEMP VIEW matches_incoming AS SELECT NOT EXISTS (
    (TABLE live_favorites EXCEPT TABLE incoming_favorites) UNION ALL
    (TABLE incoming_favorites EXCEPT TABLE live_favorites)
) AND NOT EXISTS (
    (TABLE live_picker EXCEPT TABLE incoming_picker) UNION ALL
    (TABLE incoming_picker EXCEPT TABLE live_picker)
) AS same;
