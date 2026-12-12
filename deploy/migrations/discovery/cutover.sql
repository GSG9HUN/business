\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout = '10s';
DO $$
BEGIN
    IF current_database() <> 'discovery_db' OR current_user = 'discovery_runtime'
       OR (SELECT array_agg(version ORDER BY version) FROM public.discovery_schema_migrations)
          IS DISTINCT FROM ARRAY[1,2,3] THEN
        RAISE EXCEPTION 'Expected Discovery v3 migration owner';
    END IF;
END $$;
LOCK TABLE public.discovery_cutover IN ACCESS EXCLUSIVE MODE;
\ir load.sql
DO $$
BEGIN
    IF EXISTS (SELECT FROM incoming_manifest WHERE reverse OR source_database = current_database()) THEN
        RAISE EXCEPTION 'Only a forward bundle may be imported';
    END IF;

    IF EXISTS (TABLE public.discovery_cutover) THEN
        IF NOT EXISTS (SELECT FROM public.discovery_cutover JOIN incoming_manifest USING (transfer_id, source_database)
                       WHERE active AND high_id = (SELECT high_id FROM watermark))
           OR NOT (SELECT same FROM matches_incoming) THEN
            RAISE EXCEPTION 'Changed, frozen or unrelated target. Refusing replay';
        END IF;
    ELSE
        IF EXISTS (TABLE live_favorites) OR EXISTS (TABLE live_picker) THEN
            RAISE EXCEPTION 'First import requires an empty Discovery target';
        END IF;
        INSERT INTO public.favorite_track(id,user_id,track_key,track_identifier,title,author,added_at_utc)
            TABLE incoming_favorites;
        INSERT INTO public.user_music_settings(user_id,search_picker_enabled) TABLE incoming_picker;
        INSERT INTO public.discovery_cutover(transfer_id,source_database,active)
            SELECT transfer_id,source_database,true FROM incoming_manifest;
    END IF;
END $$;
\ir parity.sql
GRANT SELECT, INSERT, UPDATE (search_picker_enabled) ON public.user_music_settings TO discovery_runtime;
GRANT SELECT, DELETE, INSERT (user_id, track_key, track_identifier, title, author), UPDATE (track_key)
    ON public.favorite_track TO discovery_runtime;
COMMIT;
