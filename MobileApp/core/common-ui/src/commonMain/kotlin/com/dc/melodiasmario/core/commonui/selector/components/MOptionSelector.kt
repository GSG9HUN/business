package com.dc.melodiasmario.core.commonui.selector.components

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.RadioButton
import androidx.compose.material3.RadioButtonDefaults
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.components.input.MSearchBar
import com.dc.melodiasmario.core.commonui.selector.model.MSelectorOption

/**
 * Renders option selector from the supplied parameters and forwards interaction callbacks.
 */
@Composable
fun <T> MOptionSelector(
    modifier: Modifier = Modifier,
    title: String,
    options: List<MSelectorOption<T>>,
    selectedValue: T,
    onOptionSelected: (selectedOption: T) -> Unit,
    searchEnabled: Boolean = false,
    searchPlaceholder: String = ""
) {
    var query by remember { mutableStateOf(value = "") }
    val filteredOptions = query.takeIf { searchQuery -> searchEnabled && searchQuery.isNotBlank() }
        ?.let { searchQuery ->
            options.filter { option ->
                option.title.contains(other = searchQuery, ignoreCase = true)
                    || option.subtitle?.contains(other = searchQuery, ignoreCase = true) == true
            }
        }
        ?: options

    Column(
        modifier = modifier.fillMaxWidth()
            .padding(horizontal = 20.dp, vertical = 8.dp),
        verticalArrangement = Arrangement.spacedBy(space = 12.dp)
    ) {
        MText(
            text = title,
            color = MaterialTheme.colorScheme.onSurface,
            fontWeight = FontWeight.Bold,
            textAlign = TextAlign.Start
        )

        if (searchEnabled) {
            MSearchBar(
                query = query,
                onQueryChange = { searchQuery -> query = searchQuery },
                placeholder = searchPlaceholder
            )
        }

        Column(
            modifier = Modifier.fillMaxWidth()
        ) {
            filteredOptions.forEachIndexed { index, option ->
                val selected = option.value == selectedValue

                Row(
                    modifier = Modifier.fillMaxWidth()
                        .clickable { onOptionSelected(option.value) }
                        .padding(vertical = 12.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(space = 12.dp)
                ) {
                    Column(
                        modifier = Modifier.weight(weight = 1f)
                    ) {
                        MText(
                            text = option.title,
                            color = MaterialTheme.colorScheme.onSurface,
                            fontWeight = if (selected) FontWeight.Bold else FontWeight.Normal,
                            textAlign = TextAlign.Start
                        )

                        option.subtitle?.let { subtitle ->
                            MText(
                                text = subtitle,
                                color = MaterialTheme.colorScheme.onSurfaceVariant,
                                textAlign = TextAlign.Start
                            )
                        }
                    }

                    RadioButton(
                        selected = selected,
                        onClick = { onOptionSelected(option.value) },
                        colors = RadioButtonDefaults.colors(
                            selectedColor = MaterialTheme.colorScheme.primary,
                            unselectedColor = MaterialTheme.colorScheme.onSurfaceVariant
                        )
                    )
                }

                if (index < filteredOptions.lastIndex) {
                    HorizontalDivider(
                        thickness = 1.dp,
                        color = MaterialTheme.colorScheme.outlineVariant
                    )
                }
            }
        }
    }
}
