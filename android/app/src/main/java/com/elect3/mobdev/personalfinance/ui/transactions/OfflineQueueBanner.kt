package com.elect3.mobdev.personalfinance.ui.transactions

import com.elect3.mobdev.personalfinance.ui.components.*

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.pluralStringResource
import androidx.compose.ui.res.painterResource
import androidx.compose.material3.Icon
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.LiveRegionMode
import androidx.compose.ui.semantics.heading
import androidx.compose.ui.semantics.liveRegion
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import com.elect3.mobdev.personalfinance.R
import com.elect3.mobdev.personalfinance.data.local.LocalPendingTransaction
import com.elect3.mobdev.personalfinance.domain.model.TransactionType
import com.elect3.mobdev.personalfinance.ui.theme.LocalOwliColors
import com.elect3.mobdev.personalfinance.ui.theme.LocalOwliShapes
import com.elect3.mobdev.personalfinance.ui.theme.LocalOwliTypography
import java.util.UUID

/** Signed-in only: transactions stored on this device that the server has not confirmed yet. */
data class OfflineQueueUi(
    val items: List<LocalPendingTransaction>,
    val syncing: Boolean,
    val onSync: () -> Unit,
    /** Removes a pending or rejected item from this device only. */
    val onDiscard: (UUID) -> Unit,
    /** The last sync that the server confirmed for at least one entry (null otherwise); shown once, then dismissed. */
    val synced: SyncedReport? = null,
    val onSyncedShown: () -> Unit = {},
)

/** Entries the server confirmed in one sync run, and what is still on the device afterwards. */
data class SyncedReport(val sent: Int, val remaining: Int, val rejected: Int)

@Composable
fun OfflineQueueBanner(queue: OfflineQueueUi) {
    val synced = queue.synced
    val (pendingBackground, pendingForeground) = feedbackColors(FeedbackKind.Information)
    // A confirmed sync is reported once, briefly; automatic retries that send nothing never produce a report.
    if (synced != null) LaunchedEffect(synced) { kotlinx.coroutines.delay(8_000); queue.onSyncedShown() }
    if (queue.items.isEmpty()) { if (synced != null) CaughtUp(synced); return }
    val owli = LocalOwliColors.current
    val typography = LocalOwliTypography.current
    val waiting = queue.items.filter { !it.rejected }
    val rejected = queue.items.filter { it.rejected }
    Surface(Modifier.fillMaxWidth().padding(start = 20.dp, end = 20.dp, top = 10.dp), shape = LocalOwliShapes.current.group,
        color = pendingBackground, contentColor = pendingForeground, border = BorderStroke(1.dp, owli.hairline)) {
        Column(Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            if (synced != null) FeedbackMessage(pluralStringResource(R.plurals.offline_synced_some, synced.sent, synced.sent), FeedbackKind.Success)
            if (waiting.isNotEmpty()) {
                Text(stringResource(R.string.offline_pending_title, waiting.size), style = typography.bodyStrong,
                    modifier = Modifier.semantics { heading(); liveRegion = LiveRegionMode.Polite })
                Text(stringResource(R.string.offline_pending_message), style = typography.caption, color = pendingForeground)
            }
            if (rejected.isNotEmpty()) FeedbackMessage(stringResource(R.string.offline_rejected_message, rejected.size), FeedbackKind.Error)
            queue.items.forEach { item ->
                Row(Modifier.fillMaxWidth().semantics(mergeDescendants = true) {}, verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    Column(Modifier.weight(1f)) {
                        Text(item.categoryName ?: "#${item.draft.categoryId}", style = typography.label)
                        Text(formatTransactionDate(item.draft.transactionDate) + (if (item.rejected) " · " + stringResource(R.string.offline_rejected_label) else ""),
                            style = typography.caption, color = if (item.rejected) MaterialTheme.colorScheme.error else MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                    Text((if (item.draft.type == TransactionType.Income) "+" else "−") + formatTransactionAmount(item.draft.amount, item.draft.currencyCode),
                        style = typography.amountRow)
                    // Not yet on the server (no server ID): discarding is local only. Hidden mid-sync, while it may be in flight.
                    if (item.rejected || !queue.syncing) TextButton(onClick = { queue.onDiscard(item.clientId) }, modifier = Modifier.heightIn(min = 48.dp)) {
                        Text(stringResource(R.string.offline_discard), color = MaterialTheme.colorScheme.error)
                    }
                }
            }
            if (waiting.isNotEmpty()) OutlinedButton(onClick = queue.onSync, enabled = !queue.syncing, shape = LocalOwliShapes.current.chip,
                border = BorderStroke(1.dp, owli.hairline), modifier = Modifier.heightIn(min = 48.dp)) {
                if (queue.syncing) { CircularProgressIndicator(Modifier.size(16.dp), strokeWidth = 2.dp); Spacer(Modifier.size(8.dp)) }
                Text(stringResource(if (queue.syncing) R.string.offline_syncing else R.string.offline_sync_now))
            }
        }
    }
}

/** Every offline entry is now on the server: a short confirmation in the banner's place. */
@Composable
private fun CaughtUp(report: SyncedReport) {
    val (background, foreground) = feedbackColors(FeedbackKind.Success)
    val owli = LocalOwliColors.current
    val typography = LocalOwliTypography.current
    Surface(Modifier.fillMaxWidth().padding(start = 20.dp, end = 20.dp, top = 10.dp), shape = LocalOwliShapes.current.group,
        color = owli.accentSoft, border = BorderStroke(1.dp, owli.hairline)) {
        Row(Modifier.padding(14.dp).semantics(mergeDescendants = true) { liveRegion = LiveRegionMode.Polite },
            verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp)) {
            Icon(painterResource(R.drawable.ic_cat_check), null, modifier = Modifier.size(20.dp), tint = foreground)
            Column {
                Text(stringResource(R.string.offline_caught_up_title), style = typography.bodyStrong)
                Text(pluralStringResource(R.plurals.offline_caught_up_message, report.sent, report.sent), style = typography.caption,
                    color = foreground)
            }
        }
    }
}
