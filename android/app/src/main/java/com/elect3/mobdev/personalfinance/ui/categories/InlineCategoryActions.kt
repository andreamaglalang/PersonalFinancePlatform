package com.elect3.mobdev.personalfinance.ui.categories

import androidx.compose.foundation.layout.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.ViewModelStore
import com.elect3.mobdev.personalfinance.domain.model.TransactionType
import com.elect3.mobdev.personalfinance.domain.repository.*
import com.elect3.mobdev.personalfinance.ui.components.FeedbackKind
import com.elect3.mobdev.personalfinance.ui.components.FeedbackMessage

class InlineCategoryAccess(val reads: CategoryRepository, val writes: CategoryWriteRepository,
    val isCurrent: () -> Boolean, val onExpired: () -> Unit,
    val onCatalogConfirmed: suspend (List<Category>) -> Unit = {}) {
    var revision by mutableIntStateOf(0)
        private set
    fun confirmed() { revision++ }
}

val LocalInlineCategoryAccess = staticCompositionLocalOf<InlineCategoryAccess?> { null }

/** A child dialog, not a navigation destination: parent ViewModels and rememberSaveable fields stay alive. */
@Composable
fun InlineCategoryActions(type: TransactionType, selectedId: Int?, enabled: Boolean,
    onSaved: (Category, List<Category>) -> Unit, allowAdd: Boolean = true) {
    val access = LocalInlineCategoryAccess.current ?: return
    val store = remember(access) { ViewModelStore() }
    DisposableEffect(store) { onDispose { store.clear() } }
    val model = remember(store) {
        ViewModelProvider(store, object : ViewModelProvider.Factory {
            override fun <T : androidx.lifecycle.ViewModel> create(modelClass: Class<T>): T {
                @Suppress("UNCHECKED_CAST")
                return InlineCategoryViewModel(access.reads, access.writes, access.isCurrent, access.onExpired, access.onCatalogConfirmed) as T
            }
        })[InlineCategoryViewModel::class.java]
    }
    val state by model.state.collectAsState()
    var confirmed by remember { mutableStateOf(false) }
    LaunchedEffect(state.saved) {
        state.saved?.let { access.confirmed(); onSaved(it, state.categories); confirmed = true; model.cancel() }
    }
    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        if (allowAdd) TextButton(enabled = enabled && !state.open, onClick = { confirmed = false; model.open(type) }) { Text("Add category") }
        TextButton(enabled = enabled && selectedId != null && !state.open, onClick = { confirmed = false; model.open(type, selectedId) }) { Text("Edit category") }
    }
    if (confirmed) FeedbackMessage("Category saved.", FeedbackKind.Success)
    if (state.open) AlertDialog(
        onDismissRequest = model::cancel,
        title = { Text(if (state.existing == null) "Add category" else "Edit category") },
        text = {
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                if (state.loading) LinearProgressIndicator(Modifier.fillMaxWidth())
                Text("${state.type.name} category. Changes require a connection to OWLI.")
                OutlinedTextField(state.name, model::name, label = { Text("Category name") }, singleLine = true,
                    enabled = !state.loading && !state.saving && !state.blocked)
                Row(horizontalArrangement = Arrangement.spacedBy(4.dp)) {
                    CategoryVisuals.palette.take(4).forEach { swatch ->
                        TextButton(enabled = !state.loading && !state.saving && !state.blocked,
                            onClick = { model.color(swatch.hex) }, contentPadding = PaddingValues(4.dp),
                            modifier = Modifier.semantics { contentDescription = "Category color ${swatch.hex}" }) {
                            Text(if (state.color.equals(swatch.hex, true)) "●" else "○", color = categoryColor(swatch.hex))
                        }
                    }
                }
                Text("Type, deletion and deactivation remain in Manage Categories.")
                state.message?.let { FeedbackMessage(it, state.kind) }
            }
        },
        confirmButton = { TextButton(enabled = !state.loading && !state.saving && !state.blocked, onClick = model::save) {
            Text(if (state.saving) "Saving…" else "Save category")
        } },
        dismissButton = { TextButton(enabled = !state.saving, onClick = model::cancel) { Text("Cancel") } },
    )
}
