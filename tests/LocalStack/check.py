"""Verify the public edge against four real isolated stores with a disposable signed subject."""
import base64
import hashlib
import hmac
import json
import sys
import time
from pathlib import Path
from urllib.error import HTTPError
from urllib.request import Request, urlopen


def encode(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=")


def token(key, issuer, audience, subject):
    header = encode(b'{"alg":"HS256","typ":"JWT"}')
    claims = {"iss": issuer, "aud": audience, "sub": subject, "exp": int(time.time()) + 90}
    signed = header + b"." + encode(json.dumps(claims).encode())
    return (signed + b"." + encode(hmac.digest(key.encode(), signed, hashlib.sha256))).decode()


def call(path, status=200, data=None, authenticated=True):
    headers = {"Authorization": "Bearer " + bearer} if authenticated else {}
    if data is not None:
        headers["Content-Type"] = "application/json"
        data = json.dumps(data).encode()
    try:
        response = urlopen(Request(origin + path, data=data, headers=headers), timeout=15)
    except HTTPError as error:
        response = error
    with response:
        if response.status != status:
            raise RuntimeError(f"{path} expected {status}, received {response.status}")
        if 200 <= status < 300:
            return json.load(response)


env = dict(line.split("=", 1) for line in Path(sys.argv[1]).read_text().splitlines() if line.startswith("MS_"))
live = sys.argv[3] == "live"
subject, guild_id = sys.argv[4:6] if live else ("42", "123")
bearer = token(env["MS_APP_AUTH_SIGNING_KEY"], env["MS_APP_AUTH_ISSUER"], env["MS_APP_AUTH_AUDIENCE"], subject)
origin = "http://" + sys.argv[2]
guild = "/api/guilds/" + guild_id
call("/api/guilds", 401, authenticated=False)
assert any(str(item["guildId"]) == guild_id for item in call("/api/guilds"))
assert call(guild + "/queue")["trackCount"] == 0
assert call(guild + "/discovery/favorites")["tracks"] == []
if live:
    created = call(guild + "/playlists", 201, {"playlistName": "Nightly"})
    if created["name"] != "Nightly" or call("/api/playlists/" + str(created["id"]))["name"] != "Nightly":
        raise RuntimeError("Playlist round trip failed")
    sys.exit(0)

assert call(guild + "/music-search?provider=ytsearch&kind=track&query=test")["results"][0]["title"] == "Sample"
history = call("/api/commands/history")
assert history["commandId"] == "history" and history["state"] == "done" and history["resultJson"] == "{}"
call("/api/commands/foreign", 403)
if sys.argv[3] == "create":
    call(guild + "/playlists", 400, {"name": "Ignored"})
    assert call(guild + "/playlists", 201, {"playlistName": "Local"})["name"] == "Local"
assert call("/api/playlists/1")["name"] == "Local"
print("Gateway, Identity, Playback, Discovery and Playlists verified", sys.argv[3])
