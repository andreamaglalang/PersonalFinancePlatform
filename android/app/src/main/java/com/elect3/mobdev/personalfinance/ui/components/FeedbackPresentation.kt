package com.elect3.mobdev.personalfinance.ui.components

import com.elect3.mobdev.personalfinance.domain.repository.NotificationKind
import com.elect3.mobdev.personalfinance.ui.plan.BudgetNotice
import com.elect3.mobdev.personalfinance.ui.categories.CatalogMessageKind

enum class FeedbackKind { Success, Error, Warning, Information }

fun budgetFeedback(notice: BudgetNotice): FeedbackKind =
    if (notice == BudgetNotice.DeleteBlocked) FeedbackKind.Warning else FeedbackKind.Success

fun catalogFeedback(kind: CatalogMessageKind): FeedbackKind = when (kind) {
    CatalogMessageKind.Added, CatalogMessageKind.Updated, CatalogMessageKind.Deleted,
    CatalogMessageKind.Deactivated, CatalogMessageKind.Reactivated -> FeedbackKind.Success
    CatalogMessageKind.Conflict, CatalogMessageKind.Unknown -> FeedbackKind.Warning
    CatalogMessageKind.Denied, CatalogMessageKind.Failed -> FeedbackKind.Error
}
data class FeedbackPalette(val background: Long, val foreground: Long)

fun feedbackPalette(kind: FeedbackKind, dark: Boolean): FeedbackPalette = if (dark) when (kind) {
    FeedbackKind.Success -> FeedbackPalette(0xFF052E16, 0xFFBBF7D0)
    FeedbackKind.Error -> FeedbackPalette(0xFF450A0A, 0xFFFECACA)
    FeedbackKind.Warning -> FeedbackPalette(0xFF451A03, 0xFFFDE68A)
    FeedbackKind.Information -> FeedbackPalette(0xFF172554, 0xFFBFDBFE)
} else when (kind) {
    FeedbackKind.Success -> FeedbackPalette(0xFFDCFCE7, 0xFF166534)
    FeedbackKind.Error -> FeedbackPalette(0xFFFEE2E2, 0xFF991B1B)
    FeedbackKind.Warning -> FeedbackPalette(0xFFFEF3C7, 0xFF92400E)
    FeedbackKind.Information -> FeedbackPalette(0xFFDBEAFE, 0xFF1E40AF)
}

fun confirmedFeedback(confirmed: Boolean, uncertain: Boolean = false): FeedbackKind = when {
    uncertain -> FeedbackKind.Warning
    confirmed -> FeedbackKind.Success
    else -> FeedbackKind.Error
}

fun notificationFeedback(kind: NotificationKind): FeedbackKind = when (kind) {
    NotificationKind.GoalMilestone, NotificationKind.GoalCompleted,
    NotificationKind.BillPaymentRecorded, NotificationKind.PasswordChanged -> FeedbackKind.Success
    NotificationKind.BillReminder, NotificationKind.BudgetAlert -> FeedbackKind.Warning
    NotificationKind.BillOverdue -> FeedbackKind.Error
    NotificationKind.MonthlySummary, NotificationKind.Other -> FeedbackKind.Information
}
