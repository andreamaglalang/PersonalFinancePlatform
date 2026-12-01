package com.elect3.mobdev.personalfinance.ui.categories

import com.elect3.mobdev.personalfinance.data.local.InMemoryCategoryPresentationStore
import com.elect3.mobdev.personalfinance.domain.model.TransactionType
import com.elect3.mobdev.personalfinance.domain.repository.*
import kotlinx.coroutines.test.runTest
import org.junit.Assert.*
import org.junit.Test

class CategoryCustomizationTest {
    @Test fun explicitDemoResetAndCategoryForgetClearOnlyTheirReconciliationMarkers() {
        val prefs=InMemoryCategoryPresentationStore();prefs.setIcon(7,"pill");prefs.acknowledgeIcon(7)
        prefs.setIcon(8,"star");prefs.acknowledgeIcon(8);prefs.forget(7)
        assertFalse(prefs.iconReconciled(7));assertNull(prefs.icon(7));assertTrue(prefs.iconReconciled(8))
        prefs.clear();assertFalse(prefs.iconReconciled(8));assertNull(prefs.icon(8))
    }
    @Test fun completeCatalogHasCanonicalKeysAndOrdering() {
        assertEquals(44,CategoryCatalogData.keys.size)
        assertEquals(CategoryCatalogData.keys.toList(),CategoryVisuals.groups.flatMap { it.icons }.map { it.key })
        assertEquals(44,CategoryCatalogData.keys.distinct().size)
    }
    @Test fun exactPresetParity() {
        assertEquals(listOf("#8B5CF6","#6366F1","#3B82F6","#06B6D4","#14B8A6","#22C55E","#84CC16","#EAB308","#F59E0B","#F97316","#EF4444","#EC4899","#D946EF","#A855F7","#64748B","#78716C"),CategoryVisuals.palette.map { it.hex })
    }
    @Test fun hexValidationRejectsInvalidAndAlphaValues() {
        listOf("#123456","#abcdef").forEach { assertTrue(CategoryColorMath.valid(it)) }
        listOf("#fff","#12345678","red","#GGGGGG","#123456 ","").forEach { assertFalse(CategoryColorMath.valid(it)) }
    }
    @Test fun hslRoundTripsAllPresetsAndCustomExtremes() {
        (CategoryCatalogData.presets+listOf("#000000","#FFFFFF","#123ABC","#808080")).forEach { color ->
            val (h,s,l)=CategoryColorMath.hsl(color);assertEquals(color,CategoryColorMath.hex(h,s,l))
        }
    }
    @Test fun fixedSuggestionsAndUnknownFallback() {
        listOf("Personal care" to "scissors","Skincare" to "scissors","Business" to "wallet","Credit card" to "card","Transpo" to "bus").forEach { (name,key) -> assertEquals(key,CategoryVisuals.defaultIconKey(name,TransactionType.Expense)) }
        assertEquals("tag",CategoryVisuals.resolvedIcon(Category(1,"Unknown",TransactionType.Expense,null,true,false,"future-icon")))
        assertEquals("pill",CategoryVisuals.resolvedIcon(Category(1,"Renamed",TransactionType.Expense,null,true,false,"pill")))
    }
    private class Writes(var answer: FinanceResult<Category>) : CategoryWriteRepository {
        val drafts=mutableListOf<CategoryDraft>()
        override suspend fun create(draft: CategoryDraft)=answer
        override suspend fun update(categoryId:Int,draft:CategoryDraft): FinanceResult<Category> { drafts+=draft; return answer }
        override suspend fun delete(categoryId:Int):FinanceResult<Unit> = FinanceResult.Success(Unit)
    }
    private val row=Category(7,"Existing",TransactionType.Expense,"#123ABC",true,false)
    @Test fun importIsExplicitFillOnlyAndIdempotentAndRetainsLocalChoice()=runTest {
        val prefs=InMemoryCategoryPresentationStore();prefs.setIcon(7,"pill")
        val writes=Writes(FinanceResult.Success(row.copy(iconKey="pill")))
        val reconciler=LegacyCategoryIconReconciler(writes,prefs){true}
        assertTrue(reconciler.reconcile(listOf(row)) is FinanceResult.Success)
        reconciler.reconcile(listOf(row))
        assertEquals(1,writes.drafts.size);assertTrue(writes.drafts.single().importIconIfMissing)
        assertEquals("pill",prefs.icon(7));assertTrue(prefs.iconReconciled(7))
    }
    @Test fun existingServerChoiceWinsWithoutWrite()=runTest {
        val prefs=InMemoryCategoryPresentationStore();prefs.setIcon(7,"pill")
        val writes=Writes(FinanceResult.Success(row));LegacyCategoryIconReconciler(writes,prefs){true}.reconcile(listOf(row.copy(iconKey="star")))
        assertTrue(writes.drafts.isEmpty());assertEquals("pill",prefs.icon(7));assertTrue(prefs.iconReconciled(7))
    }
    @Test fun explicitAutomaticServerChoiceWinsConcurrentImport()=runTest {
        val prefs=InMemoryCategoryPresentationStore();prefs.setIcon(7,"pill")
        val writes=Writes(FinanceResult.Success(row));LegacyCategoryIconReconciler(writes,prefs){true}.reconcile(listOf(row))
        assertTrue(prefs.iconReconciled(7));assertEquals("pill",prefs.icon(7))
    }
    @Test fun failedImportRetainsRetryAndAccountIsolation()=runTest {
        val prefs=InMemoryCategoryPresentationStore();prefs.setIcon(7,"pill")
        val writes=Writes(FinanceResult.Failure(FinanceFailure.Timeout))
        val reconcile=LegacyCategoryIconReconciler(writes,prefs){true};reconcile.reconcile(listOf(row))
        assertFalse(prefs.iconReconciled(7));assertEquals("pill",prefs.icon(7))
        val other=InMemoryCategoryPresentationStore();LegacyCategoryIconReconciler(writes,other){true}.reconcile(listOf(row));assertEquals(1,writes.drafts.size)
    }
    @Test fun oldApiProtectedCategoriesAndExpiredSessionNeverImported()=runTest {
        val prefs=InMemoryCategoryPresentationStore();prefs.setIcon(7,"pill");val writes=Writes(FinanceResult.Success(row))
        val reconcile=LegacyCategoryIconReconciler(writes,prefs){true}
        assertTrue(reconcile.reconcile(listOf(row.copy(iconCustomizationSupported=false))) is FinanceResult.Failure)
        reconcile.reconcile(listOf(row.copy(isSystemDefault=true)))
        LegacyCategoryIconReconciler(writes,prefs){false}.reconcile(listOf(row))
        assertTrue(writes.drafts.isEmpty());assertFalse(prefs.iconReconciled(7))
    }
    @Test fun sessionChangeDuringImportNeverAcknowledgesOtherAccount()=runTest {
        val prefs=InMemoryCategoryPresentationStore();prefs.setIcon(7,"pill");var current=true
        val writes=object:CategoryWriteRepository {
            override suspend fun create(draft:CategoryDraft):FinanceResult<Category> = error("not called")
            override suspend fun update(categoryId:Int,draft:CategoryDraft):FinanceResult<Category> {current=false;return FinanceResult.Success(row.copy(iconKey="pill"))}
            override suspend fun delete(categoryId:Int):FinanceResult<Unit> = error("not called")
        }
        assertTrue(LegacyCategoryIconReconciler(writes,prefs){current}.reconcile(listOf(row)) is FinanceResult.Failure)
        assertFalse(prefs.iconReconciled(7));assertEquals("pill",prefs.icon(7))
    }
}
