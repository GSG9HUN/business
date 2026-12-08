# Phase 10 · Queue saves and playlist loads

## Current routing

The API authorizes the mobile caller before Playback captures queue occurrences. The existing queue reader includes history, current and waiting entries. Playback preserves the requested order, checks guild ownership, compares decoded URLs and rejects duplicate occurrence IDs. Distinct occurrences may share a URL. An immutable copy crosses the Playlists boundary after the queue read ends.

Playlists checks the normalized name and writes the playlist, ordered tracks and receipt in one serializable transaction. Premium and configured limits are checked inside the transaction. No database transaction spans a network call.

Discord text and slash loads resolve a name. The durable mobile loadPlaylist command resolves an ID. Both read a consistent guild-scoped snapshot before joining voice. The existing Playback runtime decodes the complete list, checks the session generation at enqueue, then checks ownership again before starting an idle player. Playback keeps the existing start reasons and transport-specific replies. A superseded or uncertain start must not trigger another enqueue.

## Mobile compatibility

The request body and successful 201 summary remain unchanged. Missing, foreign or repeated occurrences and mismatched tracks return 400. Name, limit and request-key conflicts return 409. Authorization runs first. MobileApp is unchanged.

Clients may supply an Idempotency-Key of up to 128 characters. The API echoes it and generates a new key when absent. A separate public retry needs the same key and still requires the source occurrences to be available for capture. Clients that omit the key retain independent save attempts.

The owner scopes keys by guild and actor. The versioned SHA-256 fingerprint covers normalized name and ordered occurrence IDs, encoded identifiers and URLs. A matching replay returns the original ID even after deletion. A changed payload conflicts. Receipts outlive playlist rows. The internal client retries one ambiguous create with the frozen payload. Network failures and deadlines surface as 502 and 504 after retry. There is no fallback write.

## Deployment and rollback

Apply AddPlaylistSnapshotReceipts before deploying the updated API. Keep PlaylistSnapshots__RemoteEnabled off in phase 10. The active adapter calls the owner in process. There is one live writer and one playback runtime.

The internal v1 GET and POST routes require a signed Playback caller and matching delegated actor and guild. The caller authorizes the user and the repository scopes loaded data by guild. No public port was added. The isolated Playlists host maps the routes only with internal authentication and a registered snapshot repository. Its dedicated database registration and data transfer belong to phase 11.

Before switching, drain writes, migrate playlists and receipts together, verify ownership and configure InternalClients__playlists__BaseAddress and the dedicated signing key on callers. Verify the internal routes and disable the previous writer before resuming traffic. Roll back only to a consistent owner after draining traffic. Preserve receipts and reconcile newer writes first. Dropping the receipt table loses replay protection.

The existing session and track starter remain in the bot pending phases 21–23. Live acceptance should cover text and slash responses, mobile history order, an empty playlist, disconnect during load and a lost save response.
