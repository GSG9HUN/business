#!/bin/sh
psql -X -v ON_ERROR_STOP=1 -U postgres -d identity_db <<'SQL'
\getenv pw OWNER_PASSWORD
CREATE ROLE identity_runtime LOGIN PASSWORD :'pw';
REVOKE CONNECT ON DATABASE postgres FROM PUBLIC;
REVOKE CONNECT ON DATABASE template1 FROM PUBLIC;
\i /identity/001_initial_schema.sql
\i /identity/grant_runtime.sql
INSERT INTO guild_data (guild_id,is_premium,premium_until_utc)
VALUES (123,false,NULL),(456,true,NULL),(789,true,now()-interval '1 minute');
INSERT INTO mobile_app_users (discord_user_id,username) VALUES (42,'member');
INSERT INTO user_guilds (discord_user_id,guild_id,name,permissions)
SELECT 42,guild_id,'fixture',0 FROM guild_data;
SQL
