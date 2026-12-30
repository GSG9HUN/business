package com.dc.melodiasmario.feature.serversettings.ui.components

import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.widthIn
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.semantics.selected
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.components.settings.MSettingRow
import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange
import com.dc.melodiasmario.feature.serversettings.generated.resources.Res
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_chevron
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_dj
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_missing_role
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_none
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_shield
import com.dc.melodiasmario.feature.serversettings.presentation.ServerSettingsEvent
import com.dc.melodiasmario.feature.serversettings.presentation.state.ServerSettingsUiState
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/** Displays available Discord roles and an explicit option for clearing the assigned DJ role. */
@Composable
internal fun ServerDjRolePicker(
    uiState: ServerSettingsUiState,
    settings: ServerSettings,
    onEvent: (event: ServerSettingsEvent) -> Unit
) {
    val noRoleLabel = stringResource(resource = Res.string.ss_none)
    val selectedRoleLabel = uiState.djRoleName ?: if (settings.djRoleId == null) {
        noRoleLabel
    } else {
        stringResource(resource = Res.string.ss_missing_role)
    }

    Box(modifier = Modifier.fillMaxWidth()) {
        MSettingRow(
            icon = Res.drawable.ss_shield,
            iconTint = MaterialTheme.colorScheme.secondary,
            title = stringResource(resource = Res.string.ss_dj),
            subtitle = selectedRoleLabel,
            onClick = if (uiState.canEdit) { { onEvent(ServerSettingsEvent.SelectRole) } } else null,
            trailingContent = {
                Icon(
                    painter = painterResource(resource = Res.drawable.ss_chevron),
                    contentDescription = null,
                    tint = MaterialTheme.colorScheme.secondary
                )
            }
        )
        DropdownMenu(
            expanded = uiState.showRolePicker && uiState.canEdit,
            onDismissRequest = { onEvent(ServerSettingsEvent.DismissDialog) },
            modifier = Modifier.heightIn(max = 360.dp)
                .widthIn(min = 220.dp, max = 340.dp)
        ) {
            DjRoleOption(label = noRoleLabel, isSelected = settings.djRoleId == null) {
                onEvent(ServerSettingsEvent.Change(change = ServerSettingsChange.DjRole(roleId = null)))
            }

            settings.roles.forEach { role ->
                DjRoleOption(label = role.name, isSelected = role.id == settings.djRoleId) {
                    onEvent(ServerSettingsEvent.Change(change = ServerSettingsChange.DjRole(roleId = role.id)))
                }
            }
        }
    }
}

@Composable
private fun DjRoleOption(label: String, isSelected: Boolean, onClick: () -> Unit) {
    DropdownMenuItem(
        modifier = Modifier.semantics { selected = isSelected },
        text = {
            MText(
                text = label,
                color = if (isSelected) MaterialTheme.colorScheme.secondary else MaterialTheme.colorScheme.onSurface,
                fontWeight = if (isSelected) FontWeight.SemiBold else FontWeight.Normal
            )
        },
        onClick = onClick
    )
}
