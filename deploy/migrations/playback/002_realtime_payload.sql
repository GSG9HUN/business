DO $$
BEGIN
    IF current_database() <> 'playback_db'
        OR current_user = 'playback_runtime'
        OR (
            SELECT array_agg(version ORDER BY version)
            FROM public.playback_schema_migrations
        ) IS DISTINCT FROM ARRAY[1]
    THEN
        RAISE EXCEPTION
            'Apply migration 002 as the Playback schema owner after migration 001';
    END IF;
END $$;

ALTER TABLE public.playback_outbox
    ADD COLUMN payload_json jsonb,
    ADD COLUMN stream_version bigint;

ALTER TABLE public.playback_outbox
    ADD CONSTRAINT playback_outbox_stream_version_check
        CHECK (stream_version IS NULL OR stream_version > 0);

CREATE TABLE public.playback_stream_versions (
    guild_id numeric(20, 0) NOT NULL,
    stream text NOT NULL,
    version bigint NOT NULL,

    PRIMARY KEY (guild_id, stream),

    CONSTRAINT playback_stream_versions_version_check
        CHECK (version > 0),

    CONSTRAINT playback_stream_versions_stream_check
        CHECK (length(stream) > 0)
);

REVOKE ALL ON public.playback_stream_versions
    FROM PUBLIC;

GRANT SELECT, INSERT, UPDATE
    ON public.playback_stream_versions
    TO playback_runtime;

INSERT INTO public.playback_schema_migrations(version)
VALUES (2);