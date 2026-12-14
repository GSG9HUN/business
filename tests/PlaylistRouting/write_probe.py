"""Exercise the actual owners and restricted database roles on disposable data."""
import base64
import concurrent.futures
import json
import os
import sys
import time
import urllib.error
import urllib.request

from signing import token

origin, phase = sys.argv[1:]


def call(path="", data=None, *, guild=123, signed=None, mobile=False, actor="42",
         resource="playlists", queued=False, subject=False, method=None, expected=200):
    issuer = "playback-mobile" if queued else "mobile-gateway" if mobile else "playback"
    key = base64.b64decode(os.environ["PLAYLIST_QUEUED_KEY" if queued else "PLAYLIST_MOBILE_KEY" if mobile else "PLAYLIST_PLAYBACK_KEY"])
    headers = {"Authorization": "Bearer " + token(None if subject else str(signed or guild), key, issuer, actor),
               "Content-Type": "application/json"}
    url = f"{origin}/internal/v1/guilds/{guild}/{resource}{path}"
    if subject:
        url = origin + "/internal/v1/playlists" + path
    request = urllib.request.Request(url, None if data is None else json.dumps(data).encode(), headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=10) as response:
            status, body = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, body = error.code, error.read()
    if status != expected:
        raise RuntimeError(f"{request.get_method()} {path} returned {status}, expected {expected}")
    return json.loads(body) if body and status < 400 else None


def track(name):
    return dict(source="Queue", identifier=name, url="https://example.org/" + name)


def snapshot(query="", data=None, **options):
    return call(query, data, resource="playlist-snapshots", **options)


queue = dict(requestId="snapshot", name="Queue", tracks=[
    dict(occurrenceId=1, identifier="one", url="https://example.org/one")])
batch = dict(commandId="batch", name="Batch", tracks=[track(x) for x in ("a", "b", "c")])


def write():
    call(guild=999, expected=404)
    call(signed=456, expected=403)
    call(guild=456, mobile=True, actor="43", expected=403)
    call(guild=789, mobile=True, expected=403)
    call(mobile=True, expected=403)
    call("/import", batch, guild=456, mobile=True, expected=403)
    created = call(data=dict(name="First"))
    path = "/" + str(created["playlistId"])
    call(path + "/name", dict(expectedName="First", name="Second"), method="PUT")
    call(path + "/artwork", dict(artworkUri="https://example.org/art.jpg"), method="PUT")
    assert "art.jpg" in str(call())
    call(path + "/append-check?commandId=once", expected=204)
    call(path + "/append-check?commandId=%20", expected=400)
    with concurrent.futures.ThreadPoolExecutor(4) as pool:
        results = list(pool.map(lambda _: call(path + "/tracks", dict(
            commandId="once", expectedName="Second", track=track("one"))), range(4)))
    assert all(item["status"] == "Added" for item in results)
    assert call(path + "/tracks", dict(track=track("two")))["status"] == "Added"
    assert call(path + "/tracks", dict(track=track("three")))["status"] == "TrackLimitReached"
    call(path + "/tracks/1", method="DELETE")
    items = snapshot("?name=Second")["tracks"]
    assert len(items) == 1 and items[0]["identifier"] == "two"
    first = snapshot(data=queue, expected=201)
    assert snapshot(data=queue, expected=201) == first
    snapshot(data=dict(queue, name="Changed"), expected=409)
    assert not call(data=dict(name="OverLimit"))["playlistId"]
    call(path, method="DELETE")
    snapshot("?name=Second", expected=404)
    call("/import-check?name=Batch&commandId=batch", guild=456, expected=204)
    call("/import", dict(batch, tracks=[track("a"), track("reject")]), guild=456, expected=500)
    snapshot("?name=Batch", guild=456, expected=404)
    assert call("/import", batch, guild=456)["savedCount"] == 3
    assert len(snapshot("?name=Batch", guild=456)["tracks"]) == 3
    assert call(data=dict(name="Premium"), guild=456, mobile=True)["playlistId"]
    call("/import", batch, expected=409)
    assert call("/8/metadata", mobile=True, subject=True)["guildId"] == 456
    call("/8/metadata", mobile=True, subject=True, actor="43", expected=403)
    call("/8/metadata", queued=True, subject=True, expected=403)
    call("/import", batch, guild=456, queued=True, actor="43", expected=403)
    call("/import", batch, guild=789, queued=True, expected=403)
    assert call("/import", batch, guild=456, queued=True)["savedCount"] == 3
    saved = snapshot(data=queue, mobile=True, guild=456, expected=201)
    assert snapshot("?name=Queue", queued=True, guild=456)["playlistId"] == saved["playlistId"]
    mixed = call("/tracks/query", [first["playlistId"], saved["playlistId"]], guild=456, mobile=True)
    assert [item["playlistId"] for item in mixed] == [saved["playlistId"]]
    close = dict(commandId="late", type="savePlaylist")
    call("/settle", close, guild=456, mobile=True, expected=403)
    call("/settle", close, guild=456, expected=403)
    assert not call("/settle", close, guild=456, queued=True)["committed"]


def replay():
    assert call("/settle", dict(commandId="batch", type="savePlaylist"), guild=456, queued=True)["committed"]
    call("/import", dict(batch, commandId="late", name="Delayed"), guild=456, queued=True, expected=409)
    snapshot("?name=Delayed", guild=456, expected=404)
    assert call("/1/append-check?commandId=once")["status"] == "Added"
    assert call("/import", batch, guild=456)["savedCount"] == 3
    assert len(snapshot("?name=Batch", guild=456)["tracks"]) == 3
    assert snapshot(data=queue, expected=201)["playlistId"] == snapshot("?name=Queue")["playlistId"]


def health(expected):
    for path, status in (("live", 200), ("ready", expected)):
        try:
            with urllib.request.urlopen(f"{origin}/health/{path}", timeout=8) as response:
                actual = response.status
        except urllib.error.HTTPError as error:
            actual = error.code
        if actual != status:
            raise RuntimeError(f"health/{path} returned {actual}, expected {status}")


if phase == "missing-grant":
    health(503)
elif phase == "outage":
    health(503)
    call(data=dict(name="Unavailable"), expected=503)
    assert call("/settle", dict(commandId="batch", type="savePlaylist"), guild=456, queued=True)["committed"]
else:
    for attempt in range(45):
        try:
            call()
            break
        except (OSError, RuntimeError):
            if attempt == 44:
                raise
            time.sleep(1)
    health(200)
    {"write": write, "replay": replay}[phase]()
print(f"Playlist owner {phase} checks passed.")
