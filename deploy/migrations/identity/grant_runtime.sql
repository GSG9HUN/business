-- Requires an existing non-owner identity_runtime LOGIN role.
-- Run only against identity_db, after the migration, as the database/schema owner.
BEGIN;

DO $$
BEGIN
    IF current_database() <> 'identity_db' THEN
        RAISE EXCEPTION 'Identity grants require identity_db';
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_roles
        WHERE rolname = 'identity_runtime'
          AND rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole
          AND NOT rolreplication AND NOT rolbypassrls
    ) THEN
        RAISE EXCEPTION 'A restricted identity_runtime login role is required';
    END IF;

    IF EXISTS (
        SELECT 1 FROM pg_database
        WHERE datname = 'identity_db'
          AND pg_get_userbyid(datdba) = 'identity_runtime'
    ) OR EXISTS (
        SELECT 1 FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = 'public' AND pg_get_userbyid(c.relowner) = 'identity_runtime'
    ) OR EXISTS (
        SELECT 1 FROM pg_auth_members membership
        JOIN pg_roles member_role ON member_role.oid = membership.member
        WHERE member_role.rolname = 'identity_runtime'
    ) THEN
        RAISE EXCEPTION 'Runtime role must not own the database or objects or inherit another role';
    END IF;
END
$$;

REVOKE ALL ON DATABASE identity_db FROM PUBLIC;
REVOKE ALL ON SCHEMA public FROM PUBLIC;
REVOKE ALL ON DATABASE identity_db FROM identity_runtime;
REVOKE ALL ON SCHEMA public FROM identity_runtime;

GRANT CONNECT ON DATABASE identity_db TO identity_runtime;
GRANT USAGE ON SCHEMA public TO identity_runtime;

GRANT SELECT, INSERT, UPDATE, DELETE ON
    guild_data,
    guild_premium_audit,
    mobile_app_users,
    user_guilds,
    mobile_app_sessions,
    mobile_app_user_settings,
    guild_language_preferences
TO identity_runtime;

GRANT USAGE, SELECT ON SEQUENCE guild_premium_audit_id_seq TO identity_runtime;
GRANT SELECT ON identity_schema_migrations TO identity_runtime;

COMMIT;
