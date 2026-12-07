"""Exercise both built Debug hosts on a fresh, disposable local PostgreSQL cluster."""

import base64
import hashlib
import hmac
import json
import os
import secrets
import socket
import subprocess
import tempfile
import time
import uuid
from contextlib import contextmanager
from pathlib import Path
from urllib.error import HTTPError, URLError
from urllib.request import ProxyHandler, Request, build_opener

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
OWNER = ROOT / "src/Services/Identity/MelodiasMario.Identity.Api"
HTTP = build_opener(ProxyHandler({}))


def port():
    with socket.socket() as listener:
        listener.bind(("127.0.0.1", 0))
        return listener.getsockname()[1]


def key():
    return base64.b64encode(secrets.token_bytes(32)).decode()


def playback_token(secret, **claims):
    def encode(data):
        return base64.urlsafe_b64encode(data).rstrip(b"=")

    now = int(time.time())
    payload = dict(iss="playback", aud="identity", iat=now, exp=now + 60,
                   jti=str(uuid.uuid4()), **claims)
    unsigned = encode(b'{"alg":"HS256","typ":"JWT"}') + b"." + encode(json.dumps(payload).encode())
    signature = hmac.digest(base64.b64decode(secret), unsigned, "sha256")
    return (unsigned + b"." + encode(signature)).decode()


def request(url, method="GET", data=None, token=None, expected=200):
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    body = json.dumps(data).encode() if data is not None else None
    try:
        response = HTTP.open(Request(url, body, headers, method=method), timeout=6)
    except HTTPError as error:
        response = error
    with response:
        if response.status != expected:
            raise RuntimeError(f"{method} {url} returned {response.status}, expected {expected}")
        raw = response.read()
        if raw and response.headers.get_content_type() == "application/json":
            return json.loads(raw)


@contextmanager
def host(directory, assembly, address, settings, ready, status):
    environment = {**os.environ, **settings, "ASPNETCORE_URLS": address,
                   "ASPNETCORE_ENVIRONMENT": "Production", "Logging__LogLevel__Default": "Warning"}
    process = subprocess.Popen(["dotnet", str(directory / "bin/Debug/net9.0" / assembly)],
                               cwd=directory, env=environment)
    try:
        for _ in range(100):
            if process.poll() is not None:
                raise RuntimeError(f"{assembly} stopped during startup")
            try:
                request(address + ready, expected=status)
                break
            except URLError:
                time.sleep(0.2)
        else:
            raise TimeoutError(assembly)
        yield
    finally:
        process.terminate()
        try:
            process.wait(timeout=10)
        except subprocess.TimeoutExpired:
            process.kill()
            process.wait()


def exercise(database_port, password):
    def sql(database, statement):
        return subprocess.check_output(
            ["psql", "-XAtq", "-v", "ON_ERROR_STOP=1", "-h", "127.0.0.1",
             "-p", str(database_port), "-U", "postgres", "-d", database],
            input=statement, text=True, env={**os.environ, "PGPASSWORD": password}).strip()

    sql("postgres", "CREATE DATABASE identity_db;")
    sql("identity_db", (HERE / "001_initial_schema.sql").read_text())
    sql("postgres", "CREATE DATABASE legacy_fixture TEMPLATE identity_db;")
    sql("postgres", f"CREATE ROLE identity_runtime LOGIN PASSWORD '{password}';"
                    "REVOKE CONNECT ON DATABASE legacy_fixture FROM PUBLIC;")
    sql("identity_db", (HERE / "grant_runtime.sql").read_text())
    digest = hashlib.sha256(b"fixture-refresh").hexdigest().upper()
    sql("identity_db", f"""
        INSERT INTO guild_data(guild_id, is_premium) VALUES (123,true);
        INSERT INTO mobile_app_users(discord_user_id,username) VALUES (42,'fixture');
        INSERT INTO user_guilds(discord_user_id,guild_id,name,permissions,is_owner)
            VALUES (42,123,'fixture',1,true);
        INSERT INTO mobile_app_sessions(session_id,discord_user_id,refresh_token_hash,refresh_token_expires_at_utc)
            VALUES ('{uuid.uuid4()}',42,'{digest}',now()+interval '1 day');
    """)
    sql("legacy_fixture", """
        ALTER TABLE guild_data ADD COLUMN preferred_voice_channel_id numeric;
        INSERT INTO guild_data(guild_id,preferred_voice_channel_id) VALUES (123,987);
        CREATE TABLE subscriptions (discord_user_id numeric, guild_id numeric,
            FOREIGN KEY(discord_user_id,guild_id) REFERENCES user_guilds ON DELETE CASCADE);
    """)
    owner = f"http://127.0.0.1:{port()}"
    gateway = f"http://127.0.0.1:{port()}"
    mobile, projection, playback, signing = key(), key(), key(), key()
    owner_settings = {
        "IdentityOwner__Enabled": "true", "InternalAuth__Enabled": "true",
        "InternalAuth__Callers__mobile-gateway": mobile,
        "InternalAuth__Callers__legacy-projection": projection,
        "InternalAuth__Callers__playback": playback,
        "ConnectionStrings__Identity": f"Host=127.0.0.1;Port={database_port};Database=identity_db;"
                                       f"Username=identity_runtime;Password={password}",
        "AppAuth__SigningKey": signing, "AppAuth__Issuer": "fixture", "AppAuth__Audience": "mobile",
        "DiscordOAuth__ClientId": "fixture", "DiscordOAuth__ClientSecret": "fixture",
        "DiscordOAuth__RedirectUri": "https://example.invalid/callback",
    }
    gateway_settings = {
        "IdentityOwner__Enabled": "true", "IdentityOwner__ReplaceLegacyMemberships": "true",
        "InternalClients__AllowInsecureHttp": "true", "InternalClients__identity__BaseAddress": owner,
        "InternalClients__identity__Key": mobile, "InternalClients__projection__BaseAddress": owner,
        "InternalClients__projection__Key": projection, "POSTGRES_HOST": "127.0.0.1",
        "POSTGRES_PORT": str(database_port), "POSTGRES_DB": "legacy_fixture", "POSTGRES_USER": "postgres",
        "POSTGRES_PASSWORD": password, "APP_AUTH_SIGNING_KEY": signing, "APP_AUTH_ISSUER": "fixture",
        "APP_AUTH_AUDIENCE": "mobile", "DISCORD_OAUTH_CLIENT_ID": "fixture",
        "DISCORD_OAUTH_CLIENT_SECRET": "fixture", "DISCORD_OAUTH_REDIRECT_URI": "https://example.invalid/callback",
        "DISCORD_OAUTH_ANDROID_REDIRECT_URI": "myapp://auth", "LAVALINK_HOSTNAME": "localhost",
    }

    def start_owner():
        return host(OWNER, "MelodiasMario.Identity.Api.dll", owner, owner_settings, "/health/ready", 200)

    def start_gateway():
        return host(ROOT / "API", "API.dll", gateway, gateway_settings, "/api/profile", 401)

    auth = gateway + "/api/auth/"
    profile = gateway + "/api/profile"
    guild = owner + "/internal/v1/identity/playback/123/"
    with start_owner(), start_gateway():
        request(owner + "/internal/v1/identity/projection", "POST", expected=401)
        request(owner + "/internal/v1/identity/projection", "POST", token=playback_token(playback), expected=403)
        request(guild + "available", "POST", token=playback_token(playback))
        request(guild + "language", "PUT", {"language": "hu"},
                playback_token(playback, actor_id="42", guild_id="456"), 403)
        request(guild + "language", "PUT", {"language": "hu"},
                playback_token(playback, actor_id="42", guild_id="123"))
        assert "authorizeUrl" in request(auth + "discord/start", "POST")
        request(auth + "discord/callback?code=invalid&state=invalid", expected=400)
        request(auth + "exchange", "POST", {"ticket": "invalid"}, expected=401)
        session = request(auth + "refresh", "POST", {"refreshToken": "fixture-refresh"})
        request(auth + "refresh", "POST", {"refreshToken": "fixture-refresh"}, expected=401)
        request(profile + "/settings", "PATCH", {"theme": "dark"}, session["accessToken"])
        assert sql("legacy_fixture", "SELECT preferred_voice_channel_id FROM guild_data WHERE is_premium "
                   "AND premium_until_utc BETWEEN now() AND now()+interval '65 seconds'") == "987"
        sql("legacy_fixture", "INSERT INTO subscriptions VALUES (42,123)")
        sql("identity_db", "DELETE FROM user_guilds; UPDATE guild_data SET is_premium=false;")

    with start_owner(), start_gateway():
        assert request(guild + "available", "POST", token=playback_token(playback))["value"] == "hu"
        assert request(profile, token=session["accessToken"])["userSettings"]["theme"] == "dark"
        assert sql("legacy_fixture", "SELECT count(*) FROM subscriptions") == "0"
        assert sql("legacy_fixture", "SELECT preferred_voice_channel_id FROM guild_data WHERE NOT is_premium") == "987"
        credential = {"refreshToken": session["refreshToken"]}
        request(auth + "logout", "POST", credential, expected=204)
        request(auth + "refresh", "POST", credential, expected=401)
    pg_environment = {**os.environ, "PGHOST": "127.0.0.1", "PGPORT": str(database_port),
                      "PGUSER": "postgres", "PGPASSWORD": password}
    sql("postgres", "CREATE DATABASE restored_fixture")
    with tempfile.TemporaryFile() as backup:
        subprocess.run(["pg_dump", "-Fc", "identity_db"], stdout=backup, env=pg_environment, check=True)
        backup.seek(0)
        subprocess.run(["pg_restore", "--exit-on-error", "-d", "restored_fixture"],
                       stdin=backup, env=pg_environment, check=True)
    assert sql("restored_fixture", "SELECT theme FROM mobile_app_user_settings") == "dark"
    assert sql("restored_fixture", "SELECT revoked_at_utc IS NOT NULL FROM mobile_app_sessions") == "t"
    print("Identity owner, gateway, session rotation, restart, scope and projection checks passed.")


if __name__ == "__main__":
    if not __debug__:
        raise RuntimeError("Run without Python optimization so assertions are active.")
    with tempfile.TemporaryDirectory() as directory:
        data = Path(directory) / "cluster"
        password = secrets.token_hex(24)
        password_file = Path(directory) / "password"
        password_file.write_text(password + "\n")
        database_port = port()
        subprocess.run(["initdb", "-D", data, "-U", "postgres", "--locale=C", "-E", "UTF8",
                        "-A", "scram-sha-256", "--pwfile", password_file], check=True)
        database = subprocess.Popen(["postgres", "-D", data, "-k", "", "-h", "127.0.0.1",
                                     "-p", str(database_port)])
        try:
            for _ in range(100):
                if database.poll() is not None:
                    raise RuntimeError("Disposable PostgreSQL failed to start")
                try:
                    with socket.create_connection(("127.0.0.1", database_port), timeout=1):
                        break
                except OSError:
                    time.sleep(0.1)
            else:
                raise TimeoutError("Disposable PostgreSQL")
            exercise(database_port, password)
        finally:
            database.terminate()
            database.wait(timeout=20)
