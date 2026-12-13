# Realtime listening

MobileRealtimePostgresListener wakes the polling worker on the four legacy channels. PlaybackSubscriptions coalesces wake-ups and tracks local connections. PlaybackEventWorker also polls on timeout when the listener is disconnected.

PlaybackEventConsumer advances a guild cursor after publication. New subscriptions and gaps require a fresh set of snapshots with a stable stream head. A failed send leaves the event available for retry.

See [Playback commands and realtime delivery](../../../docs/architecture/PlaybackCommandMigration.md) for retention, authentication and recovery.
