package com.dc.melodiasmario.core.domain.auth.usecase

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.auth.AuthRepository
import com.dc.melodiasmario.core.domain.auth.SecureAuthSessionStorage
import com.dc.melodiasmario.core.domain.auth.SessionFailure
import com.dc.melodiasmario.core.model.auth.AuthSession
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.catch
import kotlinx.coroutines.flow.flow
import org.koin.core.annotation.Factory

/**
 * Exposes refresh session as a domain operation.
 */
@Factory
class RefreshSessionUseCase(
    private val authRepository: AuthRepository,
    private val secureAuthSessionStorage: SecureAuthSessionStorage
) {
    /**
     * Executes the refresh session domain operation.
     */
    operator fun invoke(): Flow<Resource<AuthSession>> = flow {
        emit(value = Resource.Loading)

        try {
            val session = secureAuthSessionStorage.getSession()
            val refreshToken = session?.refreshToken
                ?.takeIf { it.isNotBlank() }
                ?: throw SessionFailure.Missing()

            val refreshedSession = authRepository.refreshSession(refreshToken = refreshToken)

            emit(value = Resource.Success(data = refreshedSession))
        } catch (error: CancellationException) {
            throw error
        } catch (error: Exception) {
            emit(value = Resource.Error(error = error))
        }
    }
}
