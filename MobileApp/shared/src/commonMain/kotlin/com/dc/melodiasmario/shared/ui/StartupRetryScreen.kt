package com.dc.melodiasmario.shared.ui.startup

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Button
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.shared.generated.resources.Res
import com.dc.melodiasmario.shared.generated.resources.startup_refresh_failed
import com.dc.melodiasmario.shared.generated.resources.startup_retry
import com.dc.melodiasmario.shared.generated.resources.startup_settings_failed
import com.dc.melodiasmario.shared.generated.resources.startup_storage_failed
import com.dc.melodiasmario.shared.presentation.startup.AppStartupPhase
import org.jetbrains.compose.resources.StringResource
import org.jetbrains.compose.resources.stringResource

/**
 * Displays a recoverable application startup failure.
 */
@Composable
internal fun StartupRetryScreen(phase: AppStartupPhase, onRetry: () -> Unit) {
    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(all = 24.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.Center
    ) {
        MText(text = stringResource(resource = phase.errorMessage()))

        Spacer(modifier = Modifier.height(height = 16.dp))

        Button(onClick = onRetry) {
            MText(text = stringResource(resource = Res.string.startup_retry))
        }
    }
}

private fun AppStartupPhase.errorMessage(): StringResource {
    return when (this) {
        AppStartupPhase.SettingsError -> Res.string.startup_settings_failed

        AppStartupPhase.StorageError -> Res.string.startup_storage_failed

        AppStartupPhase.RefreshError -> Res.string.startup_refresh_failed

        else -> error("Unsupported startup error phase.")
    }
}
