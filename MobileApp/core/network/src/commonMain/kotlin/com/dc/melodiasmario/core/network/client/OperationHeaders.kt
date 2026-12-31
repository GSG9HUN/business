package com.dc.melodiasmario.core.network.client

import com.dc.melodiasmario.core.common.OperationContext
import io.ktor.client.plugins.api.createClientPlugin
import io.ktor.http.HttpMethod
import kotlinx.coroutines.currentCoroutineContext

/** Request header forwarded by the mobile gateway to the service handling the write. */
internal const val OPERATION_HEADER = "X-Operation-Id"

/** Attach a single origin before transmission, including for writes outside feature action runners. */
internal val operationHeaders = createClientPlugin(name = "OperationHeaders") {
    onRequest { request, _ ->
        val method = request.method

        if (method == HttpMethod.Post
            || method == HttpMethod.Put
            || method == HttpMethod.Patch
            || method == HttpMethod.Delete) {
            val context = currentCoroutineContext()[OperationContext] ?: OperationContext()
            request.headers[OPERATION_HEADER] = context.operationId
        }
    }
}
