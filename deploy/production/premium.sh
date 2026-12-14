#!/usr/bin/env bash
# Host operators only. No public admin endpoint or extra database credentials.
source "$(dirname "$0")/common.sh"
usage() {
    echo 'Usage: premium.sh status|history GUILD_ID
       premium.sh grant GUILD_ID OPERATOR_ID YYYY-MM-DDTHH:MM:SSZ|permanent
       premium.sh revoke GUILD_ID OPERATOR_ID' >&2
    exit 2
}

action=${1:-}
guild=${2:-}
operator=${3:-}
expiry=${4:-}
[[ "$guild" =~ ^[1-9][0-9]{0,19}$ ]] || usage
if [[ ${#guild} == 20 && "$guild" > 18446744073709551615 ]]; then usage; fi
sql=("${stack[@]}" exec -T identity-db psql -X -U identity_runtime -d identity_db
    -v ON_ERROR_STOP=1 -v guild="$guild" -P pager=off)
case "$action" in
    status)
        [[ $# == 2 ]] || usage
        "${sql[@]}" <<'SQL'
SELECT guild_id, is_premium AND (premium_until_utc IS NULL OR premium_until_utc > now()) AS active,
       premium_until_utc, updated_at_utc
FROM guild_data WHERE guild_id = :'guild'::numeric;
SQL
        exit ;;
    history)
        [[ $# == 2 ]] || usage
        "${sql[@]}" <<'SQL'
SELECT changed_at_utc, changed_by_user_id, old_is_premium, new_is_premium, note
FROM guild_premium_audit WHERE guild_id = :'guild'::numeric ORDER BY id DESC LIMIT 50;
SQL
        exit ;;
    grant)
        [[ $# == 4 && ( "$expiry" == permanent || "$expiry" =~ ^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}Z$ ) ]] || usage ;;
    revoke) [[ $# == 3 ]] || usage ;;
    *) usage ;;
esac
[[ "$operator" =~ ^[1-9][0-9]{0,18}$ ]] || usage
lock_operations
"${sql[@]}" -v operator_id="$operator" -v action="$action" -v expiry="$expiry" <<'SQL'
BEGIN;
SET LOCAL TIME ZONE 'UTC';
SET LOCAL lock_timeout = '5s';
-- \gset with ON_ERROR_STOP rejects an unknown guild or a non-future expiry.
SELECT guild_id AS known_guild FROM guild_data WHERE guild_id = :'guild'::numeric FOR UPDATE
\gset
SELECT (:'action' = 'grant') AS enabled,
       coalesce(nullif(nullif(:'expiry', 'permanent'), '')::timestamptz::text, '') AS until_utc
\gset
SELECT true AS valid_until WHERE :'until_utc' = '' OR nullif(:'until_utc', '')::timestamptz > clock_timestamp()
\gset
INSERT INTO guild_premium_audit(guild_id, changed_by_user_id, old_is_premium, new_is_premium, note)
SELECT guild_id, :'operator_id'::bigint, is_premium, :'enabled'::boolean,
       format('operator CLI %s, expiry %s -> %s', :'action', coalesce(premium_until_utc::text, 'none'),
              coalesce(nullif(:'until_utc', ''), 'none'))
FROM guild_data WHERE guild_id = :'known_guild'::numeric;
UPDATE guild_data SET is_premium = :'enabled'::boolean,
    premium_until_utc = nullif(:'until_utc', '')::timestamptz, updated_at_utc = clock_timestamp()
WHERE guild_id = :'known_guild'::numeric RETURNING guild_id, is_premium, premium_until_utc;
COMMIT;
SQL
