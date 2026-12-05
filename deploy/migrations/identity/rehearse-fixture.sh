#!/usr/bin/env bash
# Exercises the versioned SQL against an entirely disposable PostgreSQL cluster.
set -euo pipefail

script_directory="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
work_directory="$(mktemp -d)"
container_name="identity-rehearsal-${RANDOM}-$$"

cleanup() {
    docker rm -f "$container_name" >/dev/null 2>&1 || true
    rm -rf "$work_directory"
}
trap cleanup EXIT

mkdir -p "$work_directory/source" "$work_directory/target"

docker run --rm -d \
    --name "$container_name" \
    --network none \
    -e POSTGRES_PASSWORD=disposable-fixture-only \
    -e POSTGRES_DB=identity_db \
    -v "$script_directory:/migrations:ro" \
    -v "$work_directory:/exports" \
    postgres:16-alpine >/dev/null

for attempt in {1..60}; do
    if docker exec "$container_name" pg_isready -h 127.0.0.1 -U postgres -d identity_db >/dev/null 2>&1; then
        break
    fi
    sleep 1
done

run_psql() {
    docker exec -i "$container_name" psql -X -v ON_ERROR_STOP=1 -U postgres "$@"
}

run_psql -d identity_db -f /migrations/001_initial_schema.sql
run_psql -d postgres -c 'CREATE DATABASE dc_bot TEMPLATE identity_db'

# Synthetic legacy data, including fields that must remain outside Identity.
run_psql -d dc_bot <<'SQL'
ALTER TABLE guild_data ADD COLUMN is_twenty_four_seven_enabled boolean NOT NULL DEFAULT false;
ALTER TABLE guild_data ADD COLUMN preferred_voice_channel_id numeric(20,0);
ALTER TABLE guild_data ADD COLUMN preferred_text_channel_id numeric(20,0);
CREATE TABLE guild_queue_item (id bigint PRIMARY KEY);
INSERT INTO guild_queue_item VALUES (42);

INSERT INTO guild_data (guild_id, is_premium, is_twenty_four_seven_enabled, preferred_voice_channel_id)
VALUES (18446744073709551614, true, true, 123);

INSERT INTO guild_premium_audit (id, guild_id, old_is_premium, new_is_premium, note)
VALUES (17, 18446744073709551614, false, true, 'synthetic fixture');

INSERT INTO mobile_app_users (discord_user_id, username, global_name)
VALUES (18446744073709551615, 'fixture', 'Synthetic User');

INSERT INTO user_guilds (discord_user_id, guild_id, name, permissions, is_owner)
VALUES (18446744073709551615, 18446744073709551614, 'fixture guild', 18446744073709551615, true);

INSERT INTO mobile_app_sessions (session_id, discord_user_id, refresh_token_hash, refresh_token_expires_at_utc)
VALUES ('00000000-0000-0000-0000-000000000042', 18446744073709551615, 'synthetic-not-a-token-hash', '2030-01-01T00:00:00Z');

INSERT INTO mobile_app_user_settings (discord_user_id, language_code, theme, haptic_feedback_enabled)
VALUES (18446744073709551615, 'hu', 'dark', false);
SQL

run_copy_script() {
    local export_directory="$1"
    shift
    docker exec -i -w "/exports/$export_directory" "$container_name" \
        psql -X -v ON_ERROR_STOP=1 -U postgres "$@"
}

run_copy_script source -d dc_bot -f /migrations/export_owner_data.sql
run_copy_script source -d identity_db -f /migrations/import_owner_data.sql
run_copy_script target -d identity_db -f /migrations/export_owner_data.sql

diff -r "$work_directory/source" "$work_directory/target"

# Importing into a nonempty target must fail without overwriting existing data.
if run_copy_script source -d identity_db -f /migrations/import_owner_data.sql; then
    echo "Expected the second import to fail."
    exit 1
fi

run_copy_script target -d identity_db -f /migrations/export_owner_data.sql
diff -r "$work_directory/source" "$work_directory/target"

test "$(run_psql -d identity_db -Atc "SELECT nextval(pg_get_serial_sequence('guild_premium_audit', 'id'))")" = "18"
test "$(run_psql -d identity_db -Atc "SELECT to_regclass('public.guild_queue_item') IS NULL")" = "t"
test "$(run_psql -d identity_db -Atc "SELECT count(*) FROM information_schema.columns WHERE table_name = 'guild_data' AND column_name = 'is_twenty_four_seven_enabled'")" = "0"
test "$(run_psql -d dc_bot -Atc "SELECT is_twenty_four_seven_enabled FROM guild_data")" = "t"

printf 'guild_id,language_code\n18446744073709551614,hu\n' > "$work_directory/source/guild_language_preferences.csv"

run_copy_script source -d identity_db -f /migrations/import_guild_language.sql
original_preference="$(run_psql -d identity_db -Atc 'SELECT language_code, updated_at_utc FROM guild_language_preferences')"

run_copy_script source -d identity_db -f /migrations/import_guild_language.sql
test "$(run_psql -d identity_db -Atc 'SELECT language_code, updated_at_utc FROM guild_language_preferences')" = "$original_preference"

printf 'guild_id,language_code\n999999,hu\n' > "$work_directory/source/guild_language_preferences.csv"

if run_copy_script source -d identity_db -f /migrations/import_guild_language.sql; then
    echo "Expected import of an unknown guild to fail."
    exit 1
fi

test "$(run_psql -d identity_db -Atc 'SELECT count(*) FROM guild_language_preferences')" = "1"

docker exec "$container_name" pg_dump -U postgres -d identity_db -Fc > "$work_directory/identity.fixture.dump"
run_psql -d postgres -c 'CREATE DATABASE identity_restore'
docker exec -i "$container_name" pg_restore -U postgres -d identity_restore --exit-on-error < "$work_directory/identity.fixture.dump"

test "$(run_psql -d identity_restore -Atc 'SELECT count(*) FROM mobile_app_sessions')" = "1"
test "$(run_psql -d identity_restore -Atc 'SELECT language_code FROM guild_language_preferences')" = "hu"
test "$(run_psql -d identity_restore -Atc 'SELECT max(version) FROM identity_schema_migrations')" = "1"

echo "Identity fixture export/import, replay protection, sequence, language and restore checks passed."
