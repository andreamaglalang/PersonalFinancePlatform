package com.elect3.mobdev.personalfinance.ui.categories

import androidx.lifecycle.ViewModel
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.ViewModelStore
import com.elect3.mobdev.personalfinance.domain.model.TransactionType
import com.elect3.mobdev.personalfinance.domain.repository.*
import com.elect3.mobdev.personalfinance.testutil.MainDispatcherRule
import com.elect3.mobdev.personalfinance.ui.components.FeedbackKind
import com.elect3.mobdev.personalfinance.ui.transactions.add.AddTransactionViewModel
import com.elect3.mobdev.personalfinance.ui.transactions.add.FormWorkflow
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.*
import org.junit.After
import org.junit.Assert.*
import org.junit.Rule
import org.junit.Test
import java.time.LocalDate

@OptIn(ExperimentalCoroutinesApi::class)
class InlineCategoryViewModelTest {
    @get:Rule val main = MainDispatcherRule()
    private val store = ViewModelStore()
    @After fun clear() = store.clear()
    private var next = 0
    private inline fun <reified T : ViewModel> own(crossinline make: () -> T): T = ViewModelProvider(store, object : ViewModelProvider.Factory {
        override fun <V : ViewModel> create(modelClass: Class<V>): V { @Suppress("UNCHECKED_CAST") return make() as V }
    })["inline${next++}", T::class.java]
    private fun cat(id: Int, name: String, type: TransactionType = TransactionType.Expense, active: Boolean = true, shared: Boolean = false) = Category(id, name, type, null, active, shared)
    private inner class Repo : CategoryRepository, CategoryWriteRepository {
        val rows = mutableListOf(cat(1, "Food"))
        var readFailure: FinanceFailure? = null
        var writeFailure: FinanceFailure? = null
        var pending: CompletableDeferred<Unit>? = null
        var appliedUnknown = false
        var writes = 0
        val queries = mutableListOf<CategoryQuery>()
        override suspend fun list(query: CategoryQuery): FinanceResult<CategoryPage> {
            queries += query
            readFailure?.let { return FinanceResult.Failure(it) }
            val all = rows.filter { (query.includeInactive || it.isActive) && (query.type == null || query.type == it.type) }
            return FinanceResult.Success(CategoryPage(all.drop((query.page - 1) * query.pageSize).take(query.pageSize), query.page, query.pageSize, all.size.toLong()))
        }
        override suspend fun create(draft: CategoryDraft) = write(900, draft)
        override suspend fun update(categoryId: Int, draft: CategoryDraft) = write(categoryId, draft)
        private suspend fun write(id: Int, d: CategoryDraft): FinanceResult<Category> {
            writes++; pending?.await()
            val saved = Category(id, d.trimmedName, d.type, d.colorHex, d.isActive, false)
            if (writeFailure == null || appliedUnknown) { rows.removeAll { it.categoryId == id }; rows += saved }
            return writeFailure?.let { FinanceResult.Failure(it) } ?: FinanceResult.Success(saved)
        }
        override suspend fun delete(categoryId: Int): FinanceResult<Unit> = error("Inline editor must never delete")
    }
    private fun model(r: Repo, current: () -> Boolean = { true }, expired: () -> Unit = {}) = own { InlineCategoryViewModel(r, r, current, expired) }

    @Test fun createRefreshesAllPagesAndReturnsConfirmedIdentity() = runTest(main.dispatcher) {
        val r = Repo(); r.rows += (2..205).map { cat(it, "Category $it") }
        val m = model(r); m.open(TransactionType.Income); advanceUntilIdle()
        assertEquals(205, m.state.value.categories.size)
        m.name("  Salary  "); m.save(); advanceUntilIdle()
        assertEquals(900, m.state.value.saved!!.categoryId)
        assertEquals("Salary", m.state.value.saved!!.name)
        assertEquals(TransactionType.Income, m.state.value.saved!!.type)
        assertEquals(206, m.state.value.categories.size)
        assertEquals(FeedbackKind.Success, m.state.value.kind)
        assertTrue(r.queries.all { it.includeInactive })
    }
    @Test fun editRetainsIdentityTypeAndInactiveState() = runTest(main.dispatcher) {
        val r = Repo(); r.rows[0] = cat(1, "Food", active = false)
        val m = model(r); m.open(TransactionType.Expense, 1); advanceUntilIdle()
        m.name("Meals"); m.save(); advanceUntilIdle()
        assertEquals(cat(1, "Meals", active = false), m.state.value.saved)
        assertEquals(1, r.rows.size)
    }
    @Test fun duplicateNameIsTrimmedCaseInsensitiveAndScopedByType() = runTest(main.dispatcher) {
        val r = Repo(); val m = model(r); m.open(TransactionType.Expense); advanceUntilIdle()
        m.name(" food "); m.save(); advanceUntilIdle(); assertEquals(0, r.writes)
        assertEquals(FeedbackKind.Error, m.state.value.kind)
        m.cancel(); m.open(TransactionType.Income); advanceUntilIdle(); m.name("Food"); m.save(); advanceUntilIdle()
        assertEquals(1, r.writes)
    }
    @Test fun invalidNamesNeverReachApi() = runTest(main.dispatcher) {
        val r = Repo(); val m = model(r); m.open(TransactionType.Expense); advanceUntilIdle()
        for (name in listOf(" ", "x".repeat(51), "Bad\nName")) { m.name(name); m.save(); advanceUntilIdle() }
        assertEquals(0, r.writes); assertNull(m.state.value.saved)
    }
    @Test fun protectedMissingAndWrongTypeCategoriesCannotBeWritten() = runTest(main.dispatcher) {
        val r = Repo(); r.rows += cat(2, "Shared", shared = true); r.rows += cat(3, "Salary", TransactionType.Income)
        val m = model(r)
        for (id in listOf(2, 3, 99)) {
            m.open(TransactionType.Expense, id); advanceUntilIdle(); assertTrue(m.state.value.blocked)
            m.name("Attempt"); m.save(); advanceUntilIdle(); m.cancel()
        }
        assertEquals(0, r.writes)
    }
    @Test fun offlineOpenAndCancelPreserveParentDraft() = runTest(main.dispatcher) {
        val r = Repo()
        val parent = own { AddTransactionViewModel(r, FormWorkflow.Authenticated, "PHP") }; advanceUntilIdle()
        parent.amount("123.45"); parent.description("Unsaved expense"); parent.category(1); parent.date(LocalDate.of(2026, 12, 1))
        val before = parent.state.value
        r.readFailure = FinanceFailure.Unavailable
        val m = model(r); m.open(TransactionType.Expense); advanceUntilIdle()
        assertTrue(m.state.value.blocked); m.save(); m.cancel(); advanceUntilIdle()
        assertEquals(before, parent.state.value); assertEquals(0, r.writes); assertFalse(m.state.value.open)
    }
    @Test fun confirmedCreationAutoSelectsWithoutResettingFinancialFields() = runTest(main.dispatcher) {
        val r = Repo(); val parent = own { AddTransactionViewModel(r, FormWorkflow.Authenticated, "PHP") }; advanceUntilIdle()
        parent.amount("456.78"); parent.description("Keep this draft"); parent.date(LocalDate.of(2026, 11, 30))
        val before = parent.state.value
        val m = model(r); m.open(TransactionType.Expense); advanceUntilIdle(); m.name("Transport"); m.save(); advanceUntilIdle()
        parent.inlineCategory(m.state.value.saved!!, m.state.value.categories)
        val after = parent.state.value
        assertEquals(900, after.selectedCategoryId); assertEquals(before.amount, after.amount)
        assertEquals(before.description, after.description); assertEquals(before.date, after.date); assertEquals(before.currency, after.currency)
        assertTrue(after.categoryValid); assertNull(after.categoryError)
    }
    @Test fun repeatedSubmissionIsSingleFlight() = runTest(main.dispatcher) {
        val r = Repo(); r.pending = CompletableDeferred()
        val m = model(r); m.open(TransactionType.Expense); advanceUntilIdle(); m.name("Travel")
        m.save(); runCurrent(); m.save(); runCurrent(); assertEquals(1, r.writes)
        m.cancel(); assertTrue(m.state.value.open) // Cannot dismiss an in-flight mutation and blindly retry.
        r.pending!!.complete(Unit); advanceUntilIdle(); m.save(); advanceUntilIdle(); assertEquals(1, r.writes)
    }
    @Test fun lostConfirmationBlocksBlindRetryThenReconcilesOnReopen() = runTest(main.dispatcher) {
        val r = Repo(); r.writeFailure = FinanceFailure.Timeout; r.appliedUnknown = true
        val m = model(r); m.open(TransactionType.Expense); advanceUntilIdle(); m.name("Travel"); m.save(); advanceUntilIdle()
        assertTrue(m.state.value.blocked); assertEquals(FeedbackKind.Warning, m.state.value.kind)
        m.save(); advanceUntilIdle(); assertEquals(1, r.writes)
        m.cancel(); m.open(TransactionType.Expense); advanceUntilIdle(); m.name("Travel"); m.save(); advanceUntilIdle()
        assertEquals(1, r.writes); assertNull(m.state.value.saved)
        assertTrue(m.state.value.categories.any { it.categoryId == 900 })
    }
    @Test fun ownershipDenialDoesNotSelectOrAllowRepeatedWrite() = runTest(main.dispatcher) {
        val r = Repo(); r.writeFailure = FinanceFailure.AccessDenied
        val m = model(r); m.open(TransactionType.Expense, 1); advanceUntilIdle(); m.name("Meals"); m.save(); advanceUntilIdle()
        assertNull(m.state.value.saved); assertEquals(FeedbackKind.Error, m.state.value.kind)
        m.save(); advanceUntilIdle(); assertEquals(1, r.writes)
    }
    @Test fun accountChangeDropsLateResultAndExpiredSessionClosesEditor() = runTest(main.dispatcher) {
        val r = Repo(); r.pending = CompletableDeferred(); var current = true
        val m = model(r, { current }); m.open(TransactionType.Expense); advanceUntilIdle(); m.name("Travel"); m.save(); runCurrent()
        current = false; r.pending!!.complete(Unit); advanceUntilIdle()
        assertNull(m.state.value.saved); assertFalse(m.state.value.open)
        current = true; var expired = 0; r.readFailure = FinanceFailure.SessionExpired
        val other = model(r, { current }, { expired++ }); other.open(TransactionType.Expense); advanceUntilIdle()
        assertEquals(1, expired); assertFalse(other.state.value.open)
    }
    @Test fun failedRefreshRetainsConfirmedCategoryAndDoesNotRepeatWrite() = runTest(main.dispatcher) {
        val r = Repo(); r.pending = CompletableDeferred(); val m = model(r)
        m.open(TransactionType.Expense); advanceUntilIdle(); m.name("Travel"); m.save(); runCurrent()
        r.readFailure = FinanceFailure.Unavailable; r.pending!!.complete(Unit); advanceUntilIdle()
        assertNotNull(m.state.value.saved); assertEquals(FeedbackKind.Success, m.state.value.kind)
        assertTrue(m.state.value.categories.any { it.categoryId == 900 }); assertEquals(1, r.writes)
    }

    @Test fun confirmedCategoryIsCachedForSameAccountOfflineUse() = runTest(main.dispatcher) {
        val r = Repo()
        val cache = com.elect3.mobdev.personalfinance.data.local.InMemoryCategoryCache()
        val m = own { InlineCategoryViewModel(r, r, onCatalogConfirmed = { cache.merge(7, it) }) }
        m.open(TransactionType.Expense); advanceUntilIdle(); m.name("Travel"); m.save(); advanceUntilIdle()
        m.cancel()
        assertEquals("Travel", cache.read(7, TransactionType.Expense, false).first { it.categoryId == 900 }.name)
        assertTrue(cache.read(8, null, true).isEmpty())
    }

    @Test fun cacheFailureCannotTurnConfirmedWriteIntoRetry() = runTest(main.dispatcher) {
        val r = Repo()
        val m = own { InlineCategoryViewModel(r, r, onCatalogConfirmed = { throw java.io.IOException("fixture cache failure") }) }
        m.open(TransactionType.Expense); advanceUntilIdle(); m.name("Travel"); m.save(); advanceUntilIdle()
        assertEquals(900, m.state.value.saved!!.categoryId); assertEquals(FeedbackKind.Success, m.state.value.kind)
        m.save(); advanceUntilIdle(); assertEquals(1, r.writes)
    }
}
