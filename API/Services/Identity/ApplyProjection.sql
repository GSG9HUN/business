-- One transaction, one complete owner snapshot. Never replace guild rows or Playback fields.
CREATE TEMP TABLE incoming_snapshot ON COMMIT DROP AS SELECT CAST(@snapshot AS jsonb) AS data;
DO $$
DECLARE
    snapshot jsonb;
    captured timestamptz;
BEGIN
    SELECT data INTO STRICT snapshot FROM incoming_snapshot;
    captured := (snapshot->>'captured')::timestamptz;
    IF snapshot->>'version' IS DISTINCT FROM '1'
        OR jsonb_typeof(snapshot->'guilds') IS DISTINCT FROM 'array'
        OR jsonb_typeof(snapshot->'users') IS DISTINCT FROM 'array'
        OR jsonb_typeof(snapshot->'memberships') IS DISTINCT FROM 'array'
        OR (snapshot->'users' = '[]'::jsonb AND EXISTS (SELECT FROM mobile_app_users))
        OR (snapshot->'guilds' = '[]'::jsonb AND EXISTS (SELECT FROM guild_data))
        OR captured IS NULL OR captured < clock_timestamp() - interval '30 seconds'
        OR captured > clock_timestamp() + interval '5 seconds' THEN
        RAISE EXCEPTION 'Invalid or expired Identity snapshot';
    END IF;
END
$$;

CREATE TEMP TABLE projected_guilds ON COMMIT DROP AS
SELECT g.guild_id, g.is_premium,
    CASE WHEN g.is_premium THEN LEAST(g.premium_until_utc,
        (data->>'captured')::timestamptz + interval '60 seconds') END AS expires
FROM incoming_snapshot, jsonb_to_recordset(data->'guilds')
    AS g(guild_id numeric, is_premium boolean, premium_until_utc timestamptz);

INSERT INTO guild_data (guild_id, is_premium, premium_until_utc)
SELECT guild_id, is_premium, expires FROM projected_guilds
ON CONFLICT (guild_id) DO UPDATE SET is_premium = excluded.is_premium,
    premium_until_utc = excluded.premium_until_utc
WHERE (guild_data.is_premium, guild_data.premium_until_utc)
    IS DISTINCT FROM (excluded.is_premium, excluded.premium_until_utc);

UPDATE guild_data g SET is_premium = false, premium_until_utc = NULL
WHERE g.is_premium AND NOT EXISTS (SELECT FROM projected_guilds p WHERE p.guild_id = g.guild_id);

INSERT INTO mobile_app_users (discord_user_id, username, global_name, avatar_hash, created_at_utc, last_login_at_utc)
SELECT u.* FROM incoming_snapshot, jsonb_to_recordset(data->'users')
    AS u(discord_user_id numeric, username text, global_name text, avatar_hash text,
        created_at_utc timestamptz, last_login_at_utc timestamptz)
ON CONFLICT (discord_user_id) DO UPDATE SET username = excluded.username, global_name = excluded.global_name,
    avatar_hash = excluded.avatar_hash, last_login_at_utc = excluded.last_login_at_utc
WHERE (mobile_app_users.username, mobile_app_users.global_name, mobile_app_users.avatar_hash, mobile_app_users.last_login_at_utc)
    IS DISTINCT FROM (excluded.username, excluded.global_name, excluded.avatar_hash, excluded.last_login_at_utc);

CREATE TEMP TABLE projected_memberships ON COMMIT DROP AS
SELECT m.* FROM incoming_snapshot, jsonb_to_recordset(data->'memberships')
    AS m(discord_user_id numeric, guild_id numeric, name text, icon_hash text, permissions numeric,
        is_owner boolean, last_seen_at_utc timestamptz);
ALTER TABLE projected_memberships ADD PRIMARY KEY (discord_user_id, guild_id);

INSERT INTO user_guilds (discord_user_id, guild_id, name, icon_hash, permissions, is_owner, last_seen_at_utc)
SELECT * FROM projected_memberships
ON CONFLICT (discord_user_id, guild_id) DO UPDATE SET name = excluded.name, icon_hash = excluded.icon_hash,
    permissions = excluded.permissions, is_owner = excluded.is_owner, last_seen_at_utc = excluded.last_seen_at_utc
WHERE user_guilds.last_seen_at_utc IS DISTINCT FROM excluded.last_seen_at_utc
    OR (user_guilds.name, user_guilds.icon_hash, user_guilds.permissions, user_guilds.is_owner)
        IS DISTINCT FROM (excluded.name, excluded.icon_hash, excluded.permissions, excluded.is_owner);

-- The legacy FK cascades only revoked memberships to the corresponding realtime subscriptions.
DELETE FROM user_guilds m WHERE NOT EXISTS
    (SELECT FROM projected_memberships p WHERE p.discord_user_id = m.discord_user_id AND p.guild_id = m.guild_id);
