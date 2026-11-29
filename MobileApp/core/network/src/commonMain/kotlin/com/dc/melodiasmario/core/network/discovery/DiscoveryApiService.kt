package com.dc.melodiasmario.core.network.discovery

import com.dc.melodiasmario.core.common.AppConstants
import com.dc.melodiasmario.core.network.discovery.dto.DiscoveryPageDto
import io.ktor.client.HttpClient
import io.ktor.client.call.body
import io.ktor.client.request.delete
import io.ktor.client.request.get
import io.ktor.client.request.header
import io.ktor.client.request.parameter
import io.ktor.client.request.post
import org.koin.core.annotation.Property
import org.koin.core.annotation.Single

/** Sends authenticated discovery HTTP requests using typed serializable DTOs. */
@Single
class DiscoveryApiService(
    @Property(value = AppConstants.Properties.ApiBaseUrl) private val baseUrl: String,
    private val httpClient: HttpClient
) {
    /** Reads one view using the caller's bearer token. */
    suspend fun load(accessToken: String, guildId: String, section: String, page: Int): DiscoveryPageDto {
        val response = httpClient.get(urlString = "$baseUrl/guilds/$guildId/discovery/$section") {
            header(key = "Authorization", value = "Bearer $accessToken")
            parameter(key = "page", value = page)
        }.body<DiscoveryPageDto>()
        return response
    }

    /** Saves the expected current source and returns its confirmed personal identity. */
    suspend fun save(accessToken: String, guildId: String, expectedUri: String): DiscoveryPageDto {
        return httpClient.post(urlString = "$baseUrl/guilds/$guildId/discovery/favorites/current") {
            header(key = "Authorization", value = "Bearer $accessToken")
            parameter(key = "expectedUri", value = expectedUri)
        }.body<DiscoveryPageDto>()
    }

    /** Deletes one owner-scoped favorite. */
    suspend fun remove(accessToken: String, guildId: String, favoriteId: String) {
        httpClient.delete(urlString = "$baseUrl/guilds/$guildId/discovery/favorites/$favoriteId") {
            header(key = "Authorization", value = "Bearer $accessToken")
        }
    }

}
