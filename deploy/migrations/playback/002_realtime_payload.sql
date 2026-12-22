ALTER TABLE public.playback_outbox
ADD COLUMN payload_json jsonb,
ADD COLUMN stream_version bigint;

CREATE TABLE public.playback_stream_versions (
    guild_id numeric(20, 0) NOT NULL,
    stream text NOT NULL,
    version bigint NOT NULL,

    PRIMARY KEY (guild_id, stream),

    CONSTRAINT playback_stream_versions_version_check
        CHECK (version > 0)
);