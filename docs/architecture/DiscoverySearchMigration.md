# Discovery search and picker preferences (phase 12)

Search and preference routing are independent and **off by default**. The standalone phase 12 rehearsal stays unready. For the combined phase 14 staging transfer use the [Discovery runbook](../../deploy/migrations/discovery/README.md). Use the private endpoints directly in isolated rehearsals. This PR changes no deployment or live database.

## Boundaries

| Caller | Signed delegation to Discovery | Responsibility retained by caller |
| --- | --- | --- |
| API as `mobile-gateway` | `GET /internal/v1/guilds/{guildId}/music-search/capabilities` and `POST /internal/v1/guilds/{guildId}/music-search` with matching guild and actor | Public HTTP contract, membership, premium access and 60 requests per user per minute |
| Playback | `GET` and `PUT /internal/v1/me/search-picker` with user-only `sub` | Slash/text commands, menu, cancellation, 45-second timeout, voice membership and playback generation |

The search request carries provider, kind, query and optional page token in JSON. Discovery checks the deployment policy and cached node capabilities (30 seconds). The existing per-process provider quota is 120 requests per minute per provider, with a separate node-info budget. A replica has its own budget. Preserve replica counts during comparisons. The REST reader has no player or Discord session. Playback maps Discovery query modes to SDK values and retains track loading and playback. Lyrics and recommendations still use the local reader in phase 12.

A missing setting reads false. PUT requires an explicit `enabled` boolean. Failed remote reads close the selection. Failed writes never fall back to another database. Read status before retrying an ambiguous change.

## Private rehearsal

1. Set `InternalAuth__Enabled=true` on Discovery. Configure independent base64 keys of at least 32 random bytes for enabled callers under `InternalAuth__Callers__mobile-gateway` and `InternalAuth__Callers__playback`. Give each caller only its own matching `InternalClients__discovery__Key` and the HTTPS origin in `InternalClients__discovery__BaseAddress`.
2. For search, mirror the API's effective `MusicSearch` configuration and Lavalink credentials on Discovery. Set `DiscoverySearch__Enabled=true` there and `DiscoverySearch__RemoteEnabled=true` on the API. Compare capabilities, disabled providers, query modes, enqueue URLs and retry hints. Keep the API's Lavalink configuration for the remaining features. Disable the API switch to restore local search.
3. For picker storage provision a dedicated `discovery_db`, a migration owner and a restricted `discovery_runtime` login without other memberships or schema ownership. Run `deploy/migrations/discovery/001_search_picker.sql` once as the owner with psql and `ON_ERROR_STOP=1`. The host never applies DDL.
4. Stop all picker writers, drain outstanding requests and back up the source. In an empty private directory with `umask 077`, run the following against the frozen legacy database and the isolated target. Use psql service profiles for credentials. Set `MIGRATIONS` to the absolute path of `deploy/migrations/discovery`.

```sh
psql -X service=legacy_readonly -f "$MIGRATIONS/export-picker.sql"
psql -X service=discovery_owner -f "$MIGRATIONS/import-picker.sql"
```

The CSV contains personal identifiers. Protect it and remove it after verification. Import checks the exact key/value set in a transaction. Identical replay succeeds. Unexpected rows or conflicting values roll back the import.

5. Set `ConnectionStrings__Discovery` to the runtime login on the target and `DiscoveryPicker__Enabled=true` on Discovery. Check signed reads before starting Playback with `DiscoveryPicker__RemoteEnabled=true`. Keep the old writer stopped. Exercise status, on/off, cancel and replacement with test accounts.
6. Before any remote changes, rollback can restore the old route directly after stopping the remote writer. After writes, freeze both sides, export the current Discovery values into a separate protected directory, reconcile against the original snapshot and verify exact parity on legacy before restoring local writes. Stop on legacy drift. The forward import deliberately refuses conflicting values. Keep live traffic local until the phase 14 cutover and reverse reconciliation have been rehearsed.
