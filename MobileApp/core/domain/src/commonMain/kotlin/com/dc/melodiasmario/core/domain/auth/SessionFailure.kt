package com.dc.melodiasmario.core.domain.auth

/**
 * Represents authentication session failures
 * that require different recovery strategies.
 */
sealed class SessionFailure(message: String, cause: Throwable? = null) : Exception(message, cause) {
    class Missing : SessionFailure(message = "No refresh token found")
    class Rejected : SessionFailure(message = "Session expired")
    class Storage(cause: Throwable) : SessionFailure(
        message = "Session storage failed",
        cause = cause
    )
    class Changed : SessionFailure(message = "Session changed during the operation")
    class Timeout : SessionFailure(message = "Authentication request timed out")
}
