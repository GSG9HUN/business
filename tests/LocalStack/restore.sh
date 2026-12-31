#!/usr/bin/env bash
# Run only inside a disposable postgres:16-bookworm fixture, once before startup and once after writers stop.
set -euo pipefail
export PGUSER=postgres
unset PGHOST PGPORT
[[ -f "$PGDATA/.mm-ready" ]]
case "$POSTGRES_DB" in
    identity_db) history=identity_schema_migrations; versions=1,2,3 ;;
    playlist_db) history=playlist_schema_migrations; versions=1,2,3,4,5 ;;
    discovery_db) history=discovery_schema_migrations; versions=1,2,3,4,5 ;;
    playback_db) history=playback_schema_migrations; versions=1,2,3,4,5 ;;
    *) exit 1 ;;
esac

schema() {
    # Compare logical definitions and effective grants, independent of dump ordering, OIDs and restore DB name.
    psql -XqAt -v ON_ERROR_STOP=1 -d "$1" <<'SQL' | LC_ALL=C sort
SELECT 'table', tablename, tableowner, rowsecurity FROM pg_tables WHERE schemaname = 'public';
SELECT 'column', table_name, ordinal_position, column_name, data_type, udt_name,
    is_nullable, column_default, character_maximum_length, numeric_precision, numeric_scale,
    is_identity, identity_generation, is_generated, generation_expression, collation_name
FROM information_schema.columns WHERE table_schema = 'public';
SELECT 'constraint', conrelid::regclass, conname, pg_get_constraintdef(oid)
FROM pg_constraint WHERE connamespace = 'public'::regnamespace AND contype <> 'c';
-- PostgreSQL can move a varchar[] cast onto its elements when round-tripping an IN check.
-- Reparse each definition once on an empty temporary copy, preserving names and validation state.
CREATE TEMP TABLE check_definitions (relation_name text, constraint_name text, validated boolean, definition text);
DO $$
DECLARE
    item record;
BEGIN
    FOR item IN SELECT conrelid::regclass AS target, conname, convalidated, pg_get_constraintdef(oid) AS ddl
                FROM pg_constraint WHERE connamespace = 'public'::regnamespace AND contype = 'c'
    LOOP
        EXECUTE format('CREATE TEMP TABLE check_probe (LIKE %s)', item.target);
        EXECUTE format('ALTER TABLE check_probe ADD CONSTRAINT probe %s', item.ddl);
        INSERT INTO check_definitions
            SELECT item.target::text, item.conname, item.convalidated, pg_get_constraintdef(oid)
            FROM pg_constraint WHERE conrelid = 'pg_temp.check_probe'::regclass AND conname = 'probe';
        DROP TABLE pg_temp.check_probe;
    END LOOP;
END $$;
SELECT 'check', * FROM check_definitions;
SELECT 'index', tablename, indexdef FROM pg_indexes WHERE schemaname = 'public';
SELECT 'sequence', sequencename, sequenceowner, data_type, start_value, min_value, max_value, increment_by, cycle, cache_size
FROM pg_sequences WHERE schemaname = 'public';
SELECT 'function', proowner::regrole, md5(pg_get_functiondef(oid))
FROM pg_proc WHERE pronamespace = 'public'::regnamespace AND prokind IN ('f','p');
SELECT 'trigger', pg_get_triggerdef(t.oid) FROM pg_trigger t JOIN pg_class c ON t.tgrelid = c.oid
WHERE NOT t.tgisinternal AND c.relnamespace = 'public'::regnamespace;
SELECT 'view', viewname, viewowner, definition FROM pg_views WHERE schemaname = 'public';
SELECT 'column grant', table_name, column_name, grantee, privilege_type, is_grantable
FROM information_schema.column_privileges WHERE table_schema = 'public';
SELECT 'object grant', c.relname, a.grantee::regrole, a.privilege_type, a.is_grantable
FROM pg_class c CROSS JOIN LATERAL aclexplode(coalesce(c.relacl,
    acldefault(CASE WHEN c.relkind = 'S' THEN 's'::"char" ELSE 'r'::"char" END, c.relowner))) a
WHERE c.relnamespace = 'public'::regnamespace AND c.relkind IN ('r', 'S', 'v');
SELECT 'schema grant', a.grantee, a.privilege_type, a.is_grantable
FROM pg_namespace s CROSS JOIN LATERAL aclexplode(coalesce(s.nspacl, acldefault('n', s.nspowner))) a WHERE s.nspname = 'public';
SELECT 'function grant', p.proname, a.grantee, a.privilege_type, a.is_grantable
FROM pg_proc p CROSS JOIN LATERAL aclexplode(coalesce(p.proacl, acldefault('f', p.proowner))) a WHERE p.pronamespace = 'public'::regnamespace;
SELECT 'database grant', a.grantee, a.privilege_type, a.is_grantable
FROM pg_database d CROSS JOIN LATERAL aclexplode(coalesce(d.datacl, acldefault('d', d.datdba))) a WHERE d.datname = current_database();
SQL
}

snapshot() {
    psql -XqAt -v ON_ERROR_STOP=1 -d "$1" <<'SQL'
SELECT format('SELECT %L, count(*), md5(coalesce(string_agg(h, %L ORDER BY h), %L))
    FROM (SELECT md5(to_jsonb(t)::text) AS h FROM public.%I AS t) rows_to_hash',
    tablename, '', '', tablename)
FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename
\gexec
SELECT format('SELECT %L, last_value, is_called FROM public.%I', sequencename, sequencename)
FROM pg_sequences WHERE schemaname = 'public' ORDER BY sequencename
\gexec
SQL
}

actual=$(psql -XAt -v ON_ERROR_STOP=1 -d "$POSTGRES_DB" \
    -c "SELECT string_agg(version::text, ',' ORDER BY version) FROM public.$history")
[[ "$actual" == "$versions" ]] || { echo "Unexpected migration history in $POSTGRES_DB" >&2; exit 1; }
if [[ "$1" == baseline ]]; then
    schema "$POSTGRES_DB" | sha256sum
    exit 0
fi
[[ "$1" == restore ]]
scratch="restore_check_$$_$RANDOM"
createdb -T template0 "$scratch"
trap 'dropdb "$scratch"' EXIT
# Database-level ACLs are outside a single-database dump. Reapply the restricted connection policy.
psql -Xq -v ON_ERROR_STOP=1 -d postgres -v db="$scratch" -v runtime="$(basename "$POSTGRES_DB" _db)_runtime" <<'SQL'
REVOKE ALL ON DATABASE :"db" FROM PUBLIC;
GRANT CONNECT ON DATABASE :"db" TO :"runtime";
SQL
pg_dump --format=custom "$POSTGRES_DB" | pg_restore --exit-on-error --single-transaction --dbname="$scratch"
work=$(mktemp -d)
trap 'dropdb "$scratch"; rm -rf "$work"' EXIT
schema "$POSTGRES_DB" > "$work/source"
schema "$scratch" > "$work/restored"
# Print only differences in fixture metadata, never table contents or credentials.
diff -u "$work/source" "$work/restored" >&2
before=$(snapshot "$POSTGRES_DB")
after=$(snapshot "$scratch")
[[ -n "$before" && "$before" == "$after" ]] || { echo "Data or sequence mismatch in $POSTGRES_DB" >&2; exit 1; }
sha256sum < "$work/source"
