package com.elect3.mobdev.personalfinance.ui.components

import com.elect3.mobdev.personalfinance.domain.repository.NotificationKind
import com.elect3.mobdev.personalfinance.ui.plan.BudgetNotice
import com.elect3.mobdev.personalfinance.ui.categories.CatalogMessageKind
import org.junit.Assert.*
import org.junit.Test
import kotlin.math.pow

class FeedbackPresentationTest {
    @Test fun blockedBudgetDeletionIsNeverSuccess() {
        assertEquals(FeedbackKind.Warning, budgetFeedback(BudgetNotice.DeleteBlocked))
        for (notice in listOf(BudgetNotice.Created, BudgetNotice.Updated, BudgetNotice.Deleted))
            assertEquals(FeedbackKind.Success, budgetFeedback(notice))
    }
    @Test fun categoryOutcomesKeepRejectionsAndUnknownDeliveryDistinct() {
        for (kind in listOf(CatalogMessageKind.Added, CatalogMessageKind.Updated, CatalogMessageKind.Deleted,
            CatalogMessageKind.Deactivated, CatalogMessageKind.Reactivated)) assertEquals(FeedbackKind.Success, catalogFeedback(kind))
        assertEquals(FeedbackKind.Warning, catalogFeedback(CatalogMessageKind.Unknown))
        assertEquals(FeedbackKind.Warning, catalogFeedback(CatalogMessageKind.Conflict))
        assertEquals(FeedbackKind.Error, catalogFeedback(CatalogMessageKind.Denied))
        assertEquals(FeedbackKind.Error, catalogFeedback(CatalogMessageKind.Failed))
    }
    @Test fun successUsesRequestedGreenPair() = assertEquals(FeedbackPalette(0xFFDCFCE7, 0xFF166534), feedbackPalette(FeedbackKind.Success, false))
    @Test fun errorsUseRequestedRedPair() = assertEquals(FeedbackPalette(0xFFFEE2E2, 0xFF991B1B), feedbackPalette(FeedbackKind.Error, false))
    @Test fun warningsUseRequestedAmberPair() = assertEquals(FeedbackPalette(0xFFFEF3C7, 0xFF92400E), feedbackPalette(FeedbackKind.Warning, false))
    @Test fun informationUsesRequestedBluePair() = assertEquals(FeedbackPalette(0xFFDBEAFE, 0xFF1E40AF), feedbackPalette(FeedbackKind.Information, false))
    @Test fun bothModesMeetNormalTextContrast() {
        for (dark in listOf(false, true)) for (kind in FeedbackKind.entries) {
            val p = feedbackPalette(kind, dark)
            val a = luminance(p.background); val b = luminance(p.foreground)
            assertTrue("$kind dark=$dark must have 4.5:1 text contrast", (maxOf(a,b)+.05)/(minOf(a,b)+.05) >= 4.5)
        }
    }
    @Test fun darkModeDoesNotReusePastelBackgrounds() {
        for (kind in FeedbackKind.entries) assertNotEquals(feedbackPalette(kind, false), feedbackPalette(kind, true))
    }
    @Test fun onlyConfirmedOutcomesAreSuccess() {
        assertEquals(FeedbackKind.Success, confirmedFeedback(true))
        assertEquals(FeedbackKind.Error, confirmedFeedback(false))
        assertEquals(FeedbackKind.Warning, confirmedFeedback(false, true))
        assertEquals(FeedbackKind.Warning, confirmedFeedback(true, true))
    }
    @Test fun confirmedInboxEventsAreSuccess() {
        for (kind in listOf(NotificationKind.GoalMilestone, NotificationKind.GoalCompleted,
            NotificationKind.BillPaymentRecorded, NotificationKind.PasswordChanged))
            assertEquals(FeedbackKind.Success, notificationFeedback(kind))
    }
    @Test fun remindersAndBudgetAlertsStayWarnings() {
        assertEquals(FeedbackKind.Warning, notificationFeedback(NotificationKind.BillReminder))
        assertEquals(FeedbackKind.Warning, notificationFeedback(NotificationKind.BudgetAlert))
    }
    @Test fun overdueIsUrgentWhileSummariesAndUnknownEventsAreInformational() {
        assertEquals(FeedbackKind.Error, notificationFeedback(NotificationKind.BillOverdue))
        assertEquals(FeedbackKind.Information, notificationFeedback(NotificationKind.MonthlySummary))
        assertEquals(FeedbackKind.Information, notificationFeedback(NotificationKind.Other))
    }
    private fun luminance(argb: Long): Double {
        fun channel(shift: Int): Double {
            val c = ((argb shr shift) and 255).toDouble()/255
            return if(c <= .04045) c/12.92 else ((c+.055)/1.055).pow(2.4)
        }
        return .2126*channel(16)+.7152*channel(8)+.0722*channel(0)
    }
}
