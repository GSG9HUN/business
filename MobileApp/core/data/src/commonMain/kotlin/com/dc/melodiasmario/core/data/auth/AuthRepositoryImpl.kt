package com.dc.melodiasmario.core.data.auth

import kotlinx.coroutines.withTimeoutOrNull
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.sync.Mutex
import com.dc.melodiasmario.core.domain.auth.SessionFailure
import com.dc.melodiasmario.core.domain.auth.AuthRepository
import com.dc.melodiasmario.core.domain.auth.SecureAuthSessionStorage
import com.dc.melodiasmario.core.model.auth.AuthSession
import com.dc.melodiasmario.core.model.auth.DiscordLoginUrl
import com.dc.melodiasmario.core.network.auth.AuthRemoteDataSource
import com.dc.melodiasmario.core.network.auth.exception.RefreshRejectedException
import org.koin.core.annotation.Single
import kotlin.time.Duration.Companion.milliseconds

/**
 * Implements auth data access using the injected data sources.
 */
@Single(binds = [AuthRepository::class])
class AuthRepositoryImpl(
    private val authRemoteDataSource: AuthRemoteDataSource,
    private val secureAuthSessionStorage: SecureAuthSessionStorage,
    private val authSessionMemoryCache: AuthSessionMemoryCache
) : AuthRepository {
    private val operations = Mutex()

    override suspend fun startDiscordLogin(): DiscordLoginUrl = authRemoteDataSource.startDiscordLogin()

    override suspend fun exchangeTicket(ticket: String): AuthSession {
        val expected = authSessionMemoryCache.generation.value
        return operations.withLock {
            ensureCurrent(expected)

            val session = request { authRemoteDataSource.exchangeTicket(ticket = ticket) }

            authSessionMemoryCache.saveIfCurrent(expected, secureAuthSessionStorage, session, newAccount = true)

            session
        }
    }

    override suspend fun refreshSession(refreshToken: String): AuthSession {
        val expected = authSessionMemoryCache.generation.value
        val before = currentSession()

        if (before.refreshToken != refreshToken) {
            throw SessionFailure.Changed()
        }

        return operations.withLock {
            ensureCurrent(expected)

            val current = currentSession()

            ensureCurrent(expected)

            if (before != current) {
                return@withLock current
            }

            val refreshed = try {
                request { authRemoteDataSource.refreshSession(refreshToken = refreshToken) }

            } catch (_: RefreshRejectedException) {
                authSessionMemoryCache.clearLocal(secureAuthSessionStorage, expected)

                throw SessionFailure.Rejected()
            }

            authSessionMemoryCache.saveIfCurrent(expected, secureAuthSessionStorage, refreshed, newAccount = false)

            refreshed
        }
    }

    override suspend fun logout(refreshToken: String) {
        val expected = authSessionMemoryCache.generation.value

        if (currentSession().refreshToken != refreshToken) {
            throw SessionFailure.Changed()
        }

        operations.withLock {
            ensureCurrent(expected)

            val latest = currentSession()

            request { authRemoteDataSource.logout(refreshToken = latest.refreshToken) }

            authSessionMemoryCache.clearLocal(secureAuthSessionStorage, expected)
        }
    }

    private suspend fun currentSession(): AuthSession =
        authSessionMemoryCache.getOrLoad { secureAuthSessionStorage.getSession() } ?: throw SessionFailure.Missing()

    private fun ensureCurrent(expected: Long) {
        if (authSessionMemoryCache.generation.value != expected) {
            throw SessionFailure.Changed()
        }
    }

    private suspend fun <T : Any> request(block: suspend () -> T): T =
        withTimeoutOrNull(REQUEST_TIMEOUT_MILLIS.milliseconds) { block() } ?: throw SessionFailure.Timeout()

    private companion object {
        const val REQUEST_TIMEOUT_MILLIS = 30_000L
    }
}
