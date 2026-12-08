# Phase 08 · Playlist rename, delete and artwork

The mobile API resolves the durable ID and checks the owning guild's membership and premium status before calling Playlists Core. The Discord text commands keep their validation and localized replies. Slash deletion still requires explicit confirmation and dispatches the shared command only when confirmed. Text deletion keeps its existing behavior.

The shared use cases normalize names and artwork, propagate cancellation and map storage outcomes. The legacy adapter is the only writer. Every update or delete matches both guild and playlist ID in SQL. Discord also matches the original normalized name, so a replacement playlist cannot be modified after a concurrent rename or delete. A changed target retains the existing unsuccessful-write response. The database unique constraint handles competing renames. Deletion cascades only through the selected playlist's track FK.

Mobile routes and DTOs stay unchanged. Successful mutations return 204. Invalid names and URLs return 400, missing playlists return 404 and duplicate names return 409. Existing authentication, membership and premium responses remain in the shared access check. A null cover restores automatic artwork.

Run the legacy unit and PostgreSQL integration suites. For live acceptance, exercise text and slash rename, decline and confirm slash deletion on a disposable playlist, then verify the mobile cover override and reset. Check that another guild's identically named playlist and tracks survive.

Tests stay in the active test project alongside phase 07. Physical storage and Discord host relocation remain scheduled for phases 11 and 26. No schema, deployment or MobileApp change is required. Revert the phase commit to restore previous routing. Recover deleted data separately from a verified backup if necessary.
