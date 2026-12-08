"""Verify the disposable copied fixture through the real internal HTTP boundary."""
import base64
import hashlib
import hmac
import json
import os
import sys
import time
import urllib.error
import urllib.request
import uuid

origin = sys.argv[1]
guild = "18446744073709551615"
key = base64.b64decode(os.environ["PLAYLIST_PLAYBACK_KEY"], validate=True)


def encode(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=")


def token(actor_guild):
    now = int(time.time())
    claims = dict(iss="playback", aud="playlists", actor_id="42", guild_id=actor_guild,
                  iat=now, nbf=now, exp=now + 60, jti=uuid.uuid4().hex)
    body = encode(b'{"alg":"HS256","typ":"JWT"}') + b"." + encode(json.dumps(claims).encode())
    return (body + b"." + encode(hmac.new(key, body, hashlib.sha256).digest())).decode()


def check(path, expected, actor_guild=None, method="GET"):
    headers = {"Authorization": "Bearer " + token(actor_guild)} if actor_guild else {}
    request = urllib.request.Request(origin + path, headers=headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=4) as response:
            status, data = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, data = error.code, b""
    if status != expected:
        raise RuntimeError(f"{method} {path} returned {status}, expected {expected}")
    return data


for attempt in range(45):
    try:
        check("/health/live", 200)
        break
    except (OSError, RuntimeError):
        if attempt == 44:
            raise
        time.sleep(1)

check("/health/ready", 503)
path = f"/internal/v1/guilds/{guild}/playlist-snapshots?playlistId=7"
check(path, 401)
check(path, 403, "456")
check(path, 405, guild, "POST")
check("/internal/v1/guilds/456/playlist-snapshots?playlistId=7", 404, "456")
result = json.loads(check(path, 200, guild))
if result["playlistId"] != 7 or [track["identifier"] for track in result["tracks"]] != ["first", "second"]:
    raise RuntimeError("The copied playlist lost its identity or ordering")
empty = json.loads(check("/internal/v1/guilds/456/playlist-snapshots?name=Mix%2C%20%C5%91", 200, "456"))
if empty["playlistId"] != 8 or empty["tracks"]:
    raise RuntimeError("The empty playlist did not survive the copy")
print("Signed snapshot reads, isolation, ordering and disabled writes passed.")
