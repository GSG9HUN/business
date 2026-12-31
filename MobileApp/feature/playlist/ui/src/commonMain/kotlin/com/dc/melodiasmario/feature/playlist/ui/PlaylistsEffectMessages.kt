package com.dc.melodiasmario.feature.playlist.ui

import androidx.compose.runtime.Composable
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.feature.playlist.generated.resources.Res
import com.dc.melodiasmario.feature.playlist.generated.resources.playlists_artwork_failed
import com.dc.melodiasmario.feature.playlist.generated.resources.playlists_artwork_success
import com.dc.melodiasmario.feature.playlist.generated.resources.playlists_create_failed
import com.dc.melodiasmario.feature.playlist.generated.resources.playlists_create_success
import com.dc.melodiasmario.feature.playlist.generated.resources.playlists_delete_failed
import com.dc.melodiasmario.feature.playlist.generated.resources.playlists_delete_success
import com.dc.melodiasmario.feature.playlist.generated.resources.playlists_rename_failed
import com.dc.melodiasmario.feature.playlist.generated.resources.playlists_rename_success
import com.dc.melodiasmario.feature.playlist.presentation.PlaylistsEffect
import org.jetbrains.compose.resources.stringResource

/**
 * Provides playlists effect messages for the ui layer.
 */
internal data class PlaylistsEffectMessages(
    private val createSuccess: String,
    private val createFailed: String,
    private val renameSuccess: String,
    private val renameFailed: String,
    private val deleteSuccess: String,
    private val deleteFailed: String,
    private val artworkSuccess: String,
    private val artworkFailed: String
) {
    /**
     * Maps the supplied effect to localized toast data for a feedback effect.
     */
    fun toastDataFor(effect: PlaylistsEffect.Message): MToastData = when (effect) {
        PlaylistsEffect.Message.ArtworkSaved -> success(message = artworkSuccess, operation = FeedbackOperation.UpdatePlaylist)
        PlaylistsEffect.Message.ArtworkSaveFailed -> error(message = artworkFailed)

        PlaylistsEffect.Message.PlaylistCreated -> success(message = createSuccess, operation = FeedbackOperation.CreatePlaylist)
        PlaylistsEffect.Message.PlaylistCreateFailed -> error(message = createFailed)
        PlaylistsEffect.Message.PlaylistRenamed -> success(message = renameSuccess, operation = FeedbackOperation.UpdatePlaylist)
        PlaylistsEffect.Message.PlaylistRenameFailed -> error(message = renameFailed)
        PlaylistsEffect.Message.PlaylistDeleted -> success(message = deleteSuccess, operation = FeedbackOperation.DeletePlaylist)
        PlaylistsEffect.Message.PlaylistDeleteFailed -> error(message = deleteFailed)
    }

    private fun success(message: String, operation: FeedbackOperation?): MToastData = MToastData(
        message = message,
        type = MToastType.Success,
        operation = operation
    )

    private fun error(message: String): MToastData = MToastData(
        message = message,
        type = MToastType.Error
    )
}

/**
 * Provides playlists effect messages for the current composition.
 */
@Composable
internal fun playlistsEffectMessages(): PlaylistsEffectMessages = PlaylistsEffectMessages(
    artworkSuccess = stringResource(resource = Res.string.playlists_artwork_success),
    artworkFailed = stringResource(resource = Res.string.playlists_artwork_failed),
    createSuccess = stringResource(resource = Res.string.playlists_create_success),
    createFailed = stringResource(resource = Res.string.playlists_create_failed),
    renameSuccess = stringResource(resource = Res.string.playlists_rename_success),
    renameFailed = stringResource(resource = Res.string.playlists_rename_failed),
    deleteSuccess = stringResource(resource = Res.string.playlists_delete_success),
    deleteFailed = stringResource(resource = Res.string.playlists_delete_failed)
)
