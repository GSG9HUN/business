package com.dc.melodiasmario.core.domain.discovery

import com.dc.melodiasmario.core.model.discovery.DiscoveryPage

/** Owner-authorized discovery data; source credentials and encoded tracks remain on the server. */
interface DiscoveryRepository {

    /** Reads recommendations, favorites, lyrics, or current favorite state for a guild. */
    suspend fun load(guildId: String, section: String, page: Int = 1): DiscoveryPage

    /** Idempotently saves the displayed current track; rejects a changed source URI. */
    suspend fun saveCurrent(guildId: String, expectedUri: String): DiscoveryPage

    /** Removes a favorite belonging to the authenticated user. */
    suspend fun remove(guildId: String, favoriteId: String)
}
