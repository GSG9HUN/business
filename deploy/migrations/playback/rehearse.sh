#!/usr/bin/env bash
# Disposable cluster only. Never accepts production connection strings or role names.
set -euo pipefail
cd "$(dirname "$0")"
export LEGACY_DB=legacy PLAYBACK_DB=playback_db BOT_ROLE=legacy_bot GATEWAY_ROLE=legacy_gateway
export ARTIFACTS
ARTIFACTS=$(mktemp -d)
sql() { psql -X -v ON_ERROR_STOP=1 -d "$1" -c "$2"; }
check() { test "$(psql -XAt -v ON_ERROR_STOP=1 -d "$1" -c "$2")" = "$3"; }
reject() { if "$@"; then echo 'Expected rejection' >&2; exit 1; fi; }
sql postgres 'CREATE ROLE playback_runtime LOGIN; CREATE ROLE legacy_bot LOGIN; CREATE ROLE legacy_gateway LOGIN;'
createdb playback_db
createdb legacy
sed "s/current_database() <> 'playback_db'/current_database() <> 'legacy'/;s/ON DATABASE playback_db/ON DATABASE legacy/" 001_initial_schema.sql | psql -X -v ON_ERROR_STOP=1 -d legacy -1 -f -
sql legacy 'DROP TABLE playback_cutover; ALTER TABLE guild_data DROP CONSTRAINT projected_premium_expiry;
    GRANT ALL ON ALL TABLES IN SCHEMA public TO legacy_bot, legacy_gateway;
    REVOKE ALL ON DATABASE legacy FROM PUBLIC, playback_runtime; GRANT CONNECT ON DATABASE legacy TO legacy_bot, legacy_gateway;'
psql -X -v ON_ERROR_STOP=1 -d legacy -1 -f fixture.sql
bash cutover.sh prepare
reject bash cutover.sh freeze
sql legacy "UPDATE bot_control_commands SET status=3, completed_at_utc=now(), error_message='interrupted' WHERE command_id='in-flight'"
bash cutover.sh freeze
reject sql legacy 'SET ROLE legacy_gateway; SELECT * FROM guild_queue_item'
reject sql legacy 'SET ROLE legacy_bot; UPDATE guild_data SET preferred_voice_channel_id=NULL'
bash cutover.sh transfer
reject sql playback_db 'SET ROLE playback_runtime; SELECT * FROM guild_playback_state'
sql playback_db "UPDATE guild_playback_state SET position_seconds=99 WHERE guild_id=42"
reject bash cutover.sh verify
sql playback_db "UPDATE guild_playback_state SET position_seconds=29 WHERE guild_id=42"
bash cutover.sh activate
reject bash cutover.sh activate
check playback_db "SELECT has_database_privilege('legacy_gateway','playback_db','CONNECT') OR has_database_privilege('legacy_bot','playback_db','CONNECT')" f
check legacy "SELECT has_database_privilege('playback_runtime','legacy','CONNECT')" f
check playback_db "SELECT count(*) FROM guild_data WHERE is_premium" 0
check playback_db "SELECT count(*) FROM guild_queue_item WHERE state=4 AND playback_node_session_id='old-session'" 1
check playback_db "SELECT count(*) FROM bot_control_commands WHERE command_id='history' AND status=2" 1
check playback_db "SELECT nextval(pg_get_serial_sequence('guild_queue_item','id'))" 901
sql playback_db "SET ROLE playback_runtime; SELECT apply_playback_grants(jsonb_build_object('captured',now(),'grants',
    jsonb_build_array(jsonb_build_object('guild',42,'expires',now()+interval '1 day'))))"
check playback_db "SELECT is_premium AND premium_until_utc <= now()+interval '60 seconds' AND preferred_voice_channel_id=72 FROM guild_data WHERE guild_id=42" t
reject sql playback_db "SET ROLE playback_runtime; SELECT apply_playback_grants(jsonb_build_object('captured',now()-interval '2 minutes','grants','[]'::jsonb))"
createdb backup_check
pg_restore --exit-on-error -d backup_check "$ARTIFACTS/before.dump"
check backup_check "SELECT count(*) FROM bot_control_commands WHERE status=1" 1
echo 'Playback cutover rehearsal passed.'
