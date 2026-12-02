package com.dc.melodiasmario.core.network.discovery

import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import com.dc.melodiasmario.core.model.discovery.DiscoverySection
import org.koin.core.annotation.Single

/** Adapts typed discovery responses to domain-facing models. */
@Single(binds = [DiscoveryRemoteDataSource::class])
class DiscoveryRemoteDataSourceImpl(private val discoveryApiService: DiscoveryApiService) : DiscoveryRemoteDataSource {
    override suspend fun load(accessToken: String, guildId: String, section: DiscoverySection, page: Int): DiscoveryPage {
        return discoveryApiService.load(accessToken = accessToken, guildId = guildId, section = section, page = page)
            .toDomain()
    }

    override suspend fun getCurrentFavorite(accessToken: String, guildId: String): DiscoveryPage {
        return discoveryApiService.getCurrentFavorite(accessToken = accessToken, guildId = guildId)
            .toDomain()
    }

    override suspend fun save(accessToken: String, guildId: String, expectedUri: String): DiscoveryPage {
        return discoveryApiService.save(accessToken = accessToken, guildId = guildId, expectedUri = expectedUri)
            .toDomain()
    }

    override suspend fun remove(accessToken: String, guildId: String, favoriteId: String) {
        discoveryApiService.remove(accessToken = accessToken, guildId = guildId, favoriteId = favoriteId)
    }
}
