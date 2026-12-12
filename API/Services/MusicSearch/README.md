# Music search adapters

`MusicSearchRegistration` selects `LocalMusicSearchService` by default or `RemoteMusicSearchProvider` when `DiscoverySearch__RemoteEnabled=true`. Both implement `IMusicSearchService`. Public authorization and rate limiting remain on the API. The remote adapter delegates the authorized guild and actor, then preserves provider errors and retry hints.

Provider policy and query validation live in Discovery Core. Discovery Infrastructure owns the Lavalink REST reader, capability cache, result mapping and quota. Lyrics and recommendations still use the local reader.

See [Discovery search migration](../../../docs/architecture/DiscoverySearchMigration.md).
