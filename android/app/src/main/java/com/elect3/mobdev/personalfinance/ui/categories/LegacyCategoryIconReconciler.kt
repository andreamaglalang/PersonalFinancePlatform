package com.elect3.mobdev.personalfinance.ui.categories

import com.elect3.mobdev.personalfinance.data.local.CategoryPresentationStore
import com.elect3.mobdev.personalfinance.domain.repository.*

/** Explicit user action. The injected store and session guard belong to one account; raw choices are retained. */
internal class LegacyCategoryIconReconciler(private val writes: CategoryWriteRepository,
    private val preferences: CategoryPresentationStore, private val isCurrent: () -> Boolean) {
    suspend fun reconcile(categories: List<Category>): FinanceResult<List<Category>> {
        val confirmed=ArrayList<Category>()
        for(category in categories) {
            if(!isCurrent()) return FinanceResult.Failure(FinanceFailure.SessionExpired)
            val local=preferences.icon(category.categoryId)?.takeIf(CategoryVisuals::isKnown) ?: continue
            if(category.isSystemDefault || preferences.iconReconciled(category.categoryId)) continue
            if(!category.iconCustomizationSupported) return FinanceResult.Failure(FinanceFailure.NotConfigured)
            if(category.iconKey != null) { preferences.acknowledgeIcon(category.categoryId); continue }
            val result=writes.update(category.categoryId,CategoryDraft(category.name,category.type,category.colorHex,
                category.isActive,local,iconKeySpecified=true,importIconIfMissing=true))
            if(!isCurrent()) return FinanceResult.Failure(FinanceFailure.SessionExpired)
            when(result) {
                is FinanceResult.Failure -> return result // Preserve the unacknowledged choice on uncertain outcomes.
                is FinanceResult.Success -> {
                    if(result.value.categoryId!=category.categoryId || !result.value.iconCustomizationSupported)
                        return FinanceResult.Failure(FinanceFailure.InvalidResponse)
                    confirmed+=result.value
                    preferences.acknowledgeIcon(category.categoryId)
                }
            }
        }
        return FinanceResult.Success(confirmed)
    }
}
