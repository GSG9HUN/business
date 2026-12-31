package com.dc.melodiasmario.core.presentation

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.core.presentation.feedback.OperationFeedback
import com.dc.melodiasmario.core.presentation.feedback.emitSuccess
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.update

/**
 * Applies resource loading, success, and failure updates to presentation state and effects.
 * A null failure effect supports inline read errors without showing a toast.
 * [successOperation] enables feedback correlation for a write. Read-only actions skip the operation registry.
 * The data callback runs once after successful state reduction, outside StateFlow's retryable reducer.
 */
suspend fun <State, Effect : MviEffect, Data> Flow<Resource<Data>>.runAction(
    uiState: MutableStateFlow<State>,
    effects: MutableSharedFlow<Effect>,
    successEffect: Effect? = null,
    failureEffect: Effect? = null,
    onLoading: ((uiState: State) -> State)? = null,
    onSuccess: ((uiState: State) -> State)? = null,
    onSuccessWithData: ((uiState: State, data: Data) -> State)? = null,
    onError: ((uiState: State, error: Throwable) -> State)? = null,
    afterSuccess: (suspend () -> Unit)? = null,
    afterSuccessWithData: (suspend (data: Data) -> Unit)? = null,
    successOperation: FeedbackOperation? = null
) = OperationFeedback.track(enabled = successOperation != null) {
    collect { result ->
        when (result) {
            Resource.Loading -> {
                onLoading?.let { reducer ->
                    uiState.update(function = reducer)
                }
            }

            is Resource.Success -> {
                onSuccess?.let { reducer ->
                    uiState.update(function = reducer)
                }
                onSuccessWithData?.let { reducer ->
                    uiState.update { currentUiState -> reducer(currentUiState, result.data) }
                }
                successEffect?.let { message -> effects.emitSuccess(value = message, operation = successOperation) }
                afterSuccessWithData?.invoke(result.data)
                afterSuccess?.invoke()
            }

            is Resource.Error -> {
                onError?.let { reducer ->
                    uiState.update { currentUiState -> reducer(currentUiState, result.error) }
                }
                failureEffect?.let { errorEffect -> effects.emit(value = errorEffect) }
            }
        }
    }
}
