# Phase 09 · Playlist tracks

The [C# conventions](CSharpConventions.md) define one public ExecuteAsync per use case. The first commit applies this to catalog operations. The second adds track operations.

| Entry | Core operation | Result |
| --- | --- | --- |
| Discord add or mobile addSong | AddPlaylistTrackUseCase | Append the first match |
| Discord import or mobile savePlaylist | ImportPlaylistUseCase | Save the complete ordered snapshot and count |
| Discord or mobile removal | RemovePlaylistTrackUseCase | Remove a one-based position and close the gap |

Mobile add and import still return HTTP 202 and a durable command. The API checks access before dispatch. Playback retains the existing command names and result envelopes. Explicit network URLs require HTTP or HTTPS without credentials. Plain searches and recognized provider prefixes remain available. Invalid sources can now fail before enqueue. Removal returns 204, 400 for invalid positions and 404 for absent tracks.

The Lavalink adapter materializes provider data outside database transactions. A failed load, cancellation or serialization error cannot persist a partial import. Intentional duplicate songs retain source order. The writer rechecks ownership, active premium and configured limits on serializable retries. Discord writes pin the resolved name and ID. Mobile writes keep the durable ID. Removal pins the original track across retries and uses temporary negative positions to avoid unique index collisions.

## Deployment and recovery

Apply AddPlaylistCommandReceipt before either updated host reads commands. The nullable playlist_saved_count column records successful mobile writes in the same transaction. A repeated delivery of the same stored command returns the saved outcome without a second write. A restarted worker completes interrupted commands with receipts. Old rows have no receipt. Two separately enqueued commands have distinct IDs and may add the same song. Keep command rows through the recovery window.

Drain workers before rollback. Revert the track commit to restore the previous routes and writer. Retain the nullable column until replay is no longer possible. Reverting code cannot restore deleted tracks.

The current hosts, PostgreSQL adapter and active test project remain in place until the service and host moves. Carry receipts across the future database split before switching writers. No MobileApp or production activation change is included.

## Acceptance

Run PlaylistUseCaseConventionTests, PlaylistTrackUseCaseTests, PlaylistBotControlHandlerTests and PlaylistSnapshotTransactionTests. For live checks, compare text and slash replies, confirm mobile polling reaches a terminal result, and verify ordering after removing a middle track. Exercise a provider failure with a disposable playlist.
