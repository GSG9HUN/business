"""Measure compact UTF-8 JSON bodies and model per-event mobile traffic."""
import argparse
import csv
import json
import sys
from pathlib import Path


def size(value):
    return len(json.dumps(value, separators=(",", ":"), ensure_ascii=False, allow_nan=False).encode("utf-8"))


def samples(count):
    now = "2026-12-21T12:00:00+00:00"
    status = dict(isOnline=True, connectedVoiceChannelName="Music", connectedVoiceUserCount=3)
    player = dict(guildId="123", guildName="Demo", guildIconUrl=None, botStatus=status,
                  currentTrack=None, isPlaying=False, isPaused=False, positionSeconds=0,
                  queueTrackCount=count, isRepeating=False, isRepeatingList=False, updatedAtUtc=now,
                  volumePercent=80, skipVoteCount=None, skipVotesRequired=None)
    tracks = [dict(position=i, title=f"Track {i}", author="Artist", duration=180,
                   trackUri=f"https://example.invalid/{i}", artworkUri=None, requestedBy="Listener",
                   queueItemId=str(i), batchId="1", batchPosition=i-1, state="Queued", completedAtUtc=None)
              for i in range(1, count+1)]
    queue = dict(guildId="123", trackCount=count, tracks=tracks, displayTracks=[])
    for event, body, delta in [
        ("QueueShuffled", queue, dict(orderedIds=[t["queueItemId"] for t in tracks])),
        ("QueueItemMoved", queue, dict(queueItemId="1", index=0)),
        ("PlaybackSnapshotChanged", player, dict(volumePercent=80)),
        ("GuildBotStatusChanged", status, dict(connectedVoiceUserCount=3)),
    ]:
        yield dict(notification=dict(guildId="123", eventName=event, updatedAtUtc=now, version=42, reset=False),
                   snapshot=body, delta=delta)


def compare(case, subscribers, readers, misses):
    note, snapshot = case["notification"], case["snapshot"]
    body = size(case.get("response", snapshot))
    full = size(dict(note, snapshot=snapshot))
    invalidation = size(note)
    delta = size(dict(note, baseVersion=case.get("baseVersion", 41), delta=case["delta"]))
    return (note["eventName"], subscribers, full, invalidation, delta,
            full * subscribers, invalidation * subscribers + readers * body, readers,
            delta * subscribers + misses * body, misses)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--cases", type=Path, help="Local JSON array of sanitized comparison cases")
    parser.add_argument("--tracks", type=int, default=100)
    parser.add_argument("--subscribers", type=int, default=5)
    parser.add_argument("--readers", type=int, help="REST readers after invalidation, default all")
    parser.add_argument("--misses", type=int, default=0, help="Clients needing REST after a delta gap")
    args = parser.parse_args()
    readers = args.subscribers if args.readers is None else args.readers
    if args.tracks < 1 or not 0 <= readers <= args.subscribers or not 0 <= args.misses <= args.subscribers:
        parser.error("Use positive tracks and counts between zero and subscribers")
    cases = json.loads(args.cases.read_text(encoding="utf-8")) if args.cases else samples(args.tracks)
    writer = csv.writer(sys.stdout, lineterminator="\n")
    writer.writerow(("event", "subscribers", "snapshot_B", "notification_B", "delta_B",
                     "snapshot_total_B", "invalidation_total_B", "invalidation_GETs", "delta_total_B", "delta_GETs"))
    for case in cases:
        writer.writerow(compare(case, args.subscribers, readers, args.misses))


if __name__ == "__main__":
    main()
