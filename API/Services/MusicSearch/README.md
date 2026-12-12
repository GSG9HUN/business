# Music search adapters

`MusicSearchRegistration` selects `LocalMusicSearchService` by default or `RemoteMusicSearchProvider` when `DiscoverySearch__RemoteEnabled=true`. Both implement `IMusicSearchService`. Public authorization and rate limiting remain on the API. The remote adapter delegates the authorized guild and actor, then preserves provider errors and retry hints.

Provider policy and query validation live in Discovery Core. Discovery Infrastructure owns the Lavalink REST reader, capability cache, result mapping and quota. The local reader is needed when either search or Discovery content runs locally.

See [Discovery search migration](../../../docs/architecture/DiscoverySearchMigration.md).
