package com.dc.melodiasmario.core.network.discovery

import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import com.dc.melodiasmario.core.model.discovery.DiscoverySection

/** Supplies discovery data independently of HTTP and serialization details. */
interface DiscoveryRemoteDataSource {

    /** Reads one independently retryable discovery view. */
    suspend fun load(accessToken: String, guildId: String, section: DiscoverySection, page: Int): DiscoveryPage

    /** Reads favorite status for the current source, independently of discovery tabs. */
    suspend fun getCurrentFavorite(accessToken: String, guildId: String): DiscoveryPage

    /** Saves the displayed source after server-side URI validation. */
    suspend fun save(accessToken: String, guildId: String, expectedUri: String): DiscoveryPage

    /** Removes a personal favorite from the authenticated owner's collection. */
    suspend fun remove(accessToken: String, guildId: String, favoriteId: String)
}
