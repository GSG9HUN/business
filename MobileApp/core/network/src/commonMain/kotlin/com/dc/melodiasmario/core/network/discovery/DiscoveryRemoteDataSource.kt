package com.dc.melodiasmario.core.network.discovery

import com.dc.melodiasmario.core.model.discovery.DiscoveryPage

/** Supplies discovery data independently of HTTP and serialization details. */
interface DiscoveryRemoteDataSource {

    /** Reads one independently retryable discovery view. */
    suspend fun load(accessToken: String, guildId: String, section: String, page: Int): DiscoveryPage

    /** Saves the displayed source after server-side URI validation. */
    suspend fun save(accessToken: String, guildId: String, expectedUri: String): DiscoveryPage

    /** Removes a personal favorite from the authenticated owner's collection. */
    suspend fun remove(accessToken: String, guildId: String, favoriteId: String)
}
