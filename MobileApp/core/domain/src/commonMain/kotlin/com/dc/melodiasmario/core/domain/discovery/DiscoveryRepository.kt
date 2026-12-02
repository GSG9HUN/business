package com.dc.melodiasmario.core.domain.discovery

import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import com.dc.melodiasmario.core.model.discovery.DiscoverySection

/** Owner-authorized discovery data; source credentials and encoded tracks remain on the server. */
interface DiscoveryRepository {

    /** Reads the selected recommendations, favorites or lyrics view for a guild. */
    suspend fun load(guildId: String, section: DiscoverySection, page: Int = 1): DiscoveryPage

    /** Reads favorite status for the current source, independently of discovery tabs. */
    suspend fun getCurrentFavorite(guildId: String): DiscoveryPage

    /** Idempotently saves the displayed current track; rejects a changed source URI. */
    suspend fun saveCurrent(guildId: String, expectedUri: String): DiscoveryPage

    /** Removes a favorite belonging to the authenticated user. */
    suspend fun remove(guildId: String, favoriteId: String)
}
