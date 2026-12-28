#!/bin/sh
# Use only on an isolated test stack playing a long track with no concurrent commands.
set -eu
case "${1:-}" in ''|*[!0-9]*) echo "Usage: sh deploy/recovery-test/check.sh GUILD_ID"; exit 2;; esac
dc() { docker compose -f docker-compose.yaml -f deploy/recovery-test/compose.yaml "$@"; }
queue_state() {
    dc exec -T playback-db psql -X -v ON_ERROR_STOP=1 -At -U postgres -d playback_db -c "
      SELECT coalesce(max(version),0) FROM public.playback_outbox
        WHERE guild_id=$1 AND (event_name ILIKE '%queue%' OR event_name IN ('CurrentTrackChanged','PlaybackRestarted'));
      SELECT id,state,position FROM public.guild_queue_item WHERE guild_id=$1 ORDER BY id;"
}
before=$(queue_state "$1")
dc exec -T resume-test python /relay.py "$1"
after=$(queue_state "$1")
[ "$before" = "$after" ] || { echo "FAIL: queue or outbox changed"; exit 1; }
echo "PASS: active voice resumed and queue/outbox unchanged"
