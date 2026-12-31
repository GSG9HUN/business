"""One real Playback client. Cut only its control socket, leaving Discord voice untouched."""
import asyncio
import http.client
import json
import os
import pathlib
import re
import sys
import time

root = pathlib.Path("/tmp")
flag = root / "disconnect"
result = root / "result"
active = None
session = None
pending = None


def player(sid, guild):
    conn = http.client.HTTPConnection("lavalink", 2333, timeout=3)
    try:
        conn.request("GET", f"/v4/sessions/{sid}/players/{guild}",
                     headers={"Authorization": os.environ["NODE_PASSWORD"]})
        response = conn.getresponse()
        if response.status != 200:
            raise ValueError("player unavailable")
        data = json.load(response)
        if data["paused"] or not data["state"]["connected"]:
            raise ValueError("expected an active Discord voice connection")
        return (data["track"]["encoded"], data["voice"]["sessionId"], data["state"]["position"])
    finally:
        conn.close()


async def pump(reader, writer):
    while chunk := await reader.read(65536):
        writer.write(chunk)
        await writer.drain()


async def read_ready(remote, writer):
    # The uncompressed Lavalink server sends an unmasked JSON ready frame.
    # Forward every byte, including interleaved ping frames, without logging payloads.
    body = bytearray()
    while True:
        header = await remote.readexactly(2)
        length = header[1] & 127
        if length >= 126:
            size = 2 if length == 126 else 8
            extension = await remote.readexactly(size)
            header += extension
            length = int.from_bytes(extension, "big")
        if header[1] & 128 or header[0] & 112 or length + len(body) > 65536:
            raise ValueError("unexpected ready frame")
        data = await remote.readexactly(length)
        writer.write(header + data)
        await writer.drain()
        if header[0] & 15 in (9, 10):
            continue
        if header[0] & 15 not in (0, 1):
            raise ValueError("expected text")
        body.extend(data)
        if header[0] & 128:
            event = json.loads(body)
            if event.get("op") != "ready" or not event.get("sessionId"):
                raise ValueError("missing ready")
            return event


async def relay(reader, writer):
    global active, session, pending
    upstream = None
    tasks = set()
    try:
        head = await reader.readuntil(b"\r\n\r\n")
        remote, upstream = await asyncio.open_connection("lavalink", 2333)
        if head.startswith(b"GET /v4/websocket "):
            head = re.sub(rb"(?im)^sec-websocket-extensions:[^\r\n]*\r\n", b"", head)
        upstream.write(head)
        await upstream.drain()
        if head.startswith(b"GET /v4/websocket "):
            reply = await remote.readuntil(b"\r\n\r\n")
            writer.write(reply)
            await writer.drain()
            if b" 101 " in reply.split(b"\r\n")[0]:
                ready = await asyncio.wait_for(read_ready(remote, writer), 10)
                session = ready["sessionId"]
                active = writer
                if pending:
                    sid, guild, before = pending
                    pending = None
                    requested = re.search(rb"(?im)^session-id:[ \t]*(\S+)", head)
                    asyncio.create_task(verify(sid, guild, before, bool(
                        ready.get("resumed") is True and session == sid and
                        requested and requested[1].decode() == sid)))
        tasks = {asyncio.create_task(pump(reader, upstream)),
                 asyncio.create_task(pump(remote, writer))}
        await asyncio.wait(tasks, return_when=asyncio.FIRST_COMPLETED)
    except (OSError, ValueError, asyncio.IncompleteReadError):
        pass
    finally:
        for task in tasks:
            task.cancel()
        await asyncio.gather(*tasks, return_exceptions=True)
        if active is writer:
            active = None
        writer.close()
        if upstream:
            upstream.close()


async def verify(sid, guild, before, resumed):
    try:
        await asyncio.sleep(6)
        after = await asyncio.to_thread(player, sid, guild)
        if resumed and before[:2] == after[:2] and after[2] > before[2]:
            result.write_text("PASS")
            return
    except Exception:
        pass
    result.write_text("FAIL: session, voice identity, track or position changed")


async def monitor():
    global pending
    while True:
        await asyncio.sleep(.2)
        if not flag.exists():
            continue
        guild = flag.read_text()
        flag.unlink()
        try:
            if not (guild.isdecimal() and session and active and not pending):
                raise ValueError()
            before = await asyncio.to_thread(player, session, guild)
            if before[2] < 30000:
                raise ValueError()
            pending = session, guild, before
            active.transport.abort()
        except Exception:
            result.write_text("FAIL: play a long seekable song for 30 seconds before testing")


async def serve():
    server = await asyncio.start_server(relay, "0.0.0.0", 2333)
    async with server:
        await asyncio.gather(server.serve_forever(), monitor())


if __name__ == "__main__":
    if len(sys.argv) == 1:
        asyncio.run(serve())
    else:
        result.unlink(missing_ok=True)
        temp = root / "request"
        temp.write_text(sys.argv[1])
        temp.replace(flag)
        for _ in range(50):
            time.sleep(1)
            if result.exists():
                status = result.read_text()
                print(status)
                sys.exit(0 if status == "PASS" else 1)
        sys.exit("FAIL: no successful reconnect")
