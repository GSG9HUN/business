# Realtime delivery costs

## Collect live samples

Attach a .NET metrics listener to the gateway meter `MelodiasMario.MobileGateway.Realtime`. No payload is serialized for these metrics when the payload instrument is disabled. Collect a fixed time window per scenario and compare the same command sequence with one screen, several devices, background playback only, and a forced reconnect.

| Instrument | Interpretation |
| --- | --- |
| mobile.payload.bytes | Histogram of System.Text.Json web-default UTF-8 bytes per logical payload by topic and operation. Excludes SignalR framing, TLS and compression. |
| mobile.subscribers | Histogram of local connections requesting the topic when an event is prepared. Scoped to one account for command and user events. This measures demand before final delivery checks, not acknowledgements. |
| mobile.rest.reads | GET requests past gateway authentication, authorization and rate limiting grouped by API route template. Includes manual reads and retries. No raw URL or ID is recorded. |

Compare REST count differences against an idle run of the same duration. Keep the event count fixed. Aggregate instances separately when clients are distributed. Do not infer request causality from concurrent traffic or multiply independent percentiles. Use a unique isolated session for attribution.

## Compare strategies

Run these commands from the repository root with Python 3.9 or later.

```sh
python3 tools/realtime/compare.py --tracks 100 --subscribers 5
python3 tools/realtime/compare.py --tracks 500 --subscribers 10 --readers 2 --misses 1
```

The generated samples are synthetic. Counts are scenario inputs. The program measures compact JSON bytes, then models one notification per subscriber and one REST response per reader or missed delta. A snapshot needs no additional GET. Headers, framing, processing time, request bodies and retries are excluded. The default assumes the same data in the REST response as the snapshot. Supply a separate response for endpoints such as guild details. Delta fields represent possible future contracts, including the previous version of that resource. The gateway does not send deltas.

Pass `--cases path.json` for a local array of sanitized objects with this shape. Keep production payloads outside the repository.

```json
[
  {
    "notification": {"eventName":"QueueCleared","guildId":"123","version":45,"reset":false},
    "snapshot": {"guildId":"123","trackCount":0,"tracks":[],"displayTracks":[]},
    "response": {"guildId":"123","trackCount":0,"tracks":[],"displayTracks":[]},
    "baseVersion":41,
    "delta":{"clear":true}
  }
]
```

## Decision criteria

| Event family | Current choice | Reconsider when |
| --- | --- | --- |
| Playback, volume and presence | Snapshot for subscribed consumers | An experiment shows frequent large responses and a stable, recovery-safe delta. |
| Queue move and shuffle | Snapshot | Compare order by occurrence ID with real queue lengths, history and missed-base rates. Require a full recovery path for unknown IDs or versions. |
| Effects, settings, playlists and user changes | Invalidation | A complete small payload could replace a frequent, identical GET without losing drafts, permissions or pagination. |
| Command completion | One operation callback | Use the command status endpoint for an unresolved outcome. |
