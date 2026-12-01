package com.elect3.mobdev.personalfinance.ui.categories

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.elect3.mobdev.personalfinance.domain.model.TransactionType
import com.elect3.mobdev.personalfinance.domain.repository.*
import com.elect3.mobdev.personalfinance.ui.components.FeedbackKind
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.Job
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch

data class InlineCategoryState(
    val open: Boolean = false,
    val loading: Boolean = false,
    val saving: Boolean = false,
    val blocked: Boolean = false,
    val type: TransactionType = TransactionType.Expense,
    val existing: Category? = null,
    val categories: List<Category> = emptyList(),
    val name: String = "",
    val color: String? = "#8B5CF6",
    val iconKey: String? = null,
    val iconChanged: Boolean = false,
    val message: String? = null,
    val kind: FeedbackKind = FeedbackKind.Information,
    val saved: Category? = null,
)

/** An online-only child editor. It never owns, resets, submits or queues the parent financial draft. */
class InlineCategoryViewModel(
    private val reads: CategoryRepository,
    private val writes: CategoryWriteRepository,
    private val isCurrent: () -> Boolean = { true },
    private val onExpired: () -> Unit = {},
    private val onCatalogConfirmed: suspend (List<Category>) -> Unit = {},
) : ViewModel() {
    private val mutable = MutableStateFlow(InlineCategoryState())
    val state = mutable.asStateFlow()
    private var job: Job? = null

    fun open(type: TransactionType, id: Int? = null) {
        if (mutable.value.open || !isCurrent()) return
        mutable.value = InlineCategoryState(open = true, loading = true, type = type)
        job = viewModelScope.launch {
            when (val result = readAllCategories(reads)) {
                is FinanceResult.Success -> {
                    if (!current()) return@launch
                    val existing = result.value.firstOrNull { it.categoryId == id }
                    mutable.value = mutable.value.copy(loading = false, categories = result.value, existing = existing,
                        name = existing?.name.orEmpty(), iconKey = existing?.iconKey, color = existing?.colorHex ?: if (id == null) "#8B5CF6" else null,
                        blocked = id != null && (existing == null || existing.isSystemDefault || existing.type != type),
                        message = if (id != null && (existing == null || existing.isSystemDefault || existing.type != type))
                            "This category is protected or unavailable. Use Manage Categories for administrator changes." else null)
                }
                is FinanceResult.Failure -> {
                    if (sessionFailure(result.reason)) return@launch
                    mutable.value = mutable.value.copy(loading = false, blocked = true,
                        message = "Category changes require a connection to OWLI. Your financial draft is preserved.")
                }
            }
        }
    }

    fun name(value: String) { if (editable() && value.length <= 60) mutable.value = mutable.value.copy(name = value, message = null) }
    fun color(value: String) { if (editable()) mutable.value = mutable.value.copy(color = value) }
    fun icon(value: String?) { if (editable() && (value == null || CategoryVisuals.isKnown(value))) mutable.value = mutable.value.copy(iconKey = value, iconChanged = true) }
    fun cancel() { if (!mutable.value.saving) { job?.cancel(); mutable.value = InlineCategoryState() } }
    private fun editable() = mutable.value.open && !mutable.value.loading && !mutable.value.saving && !mutable.value.blocked && mutable.value.saved == null && isCurrent()
    private fun current(): Boolean { if (isCurrent()) return true; mutable.value = InlineCategoryState(); return false }
    private fun sessionFailure(reason: FinanceFailure): Boolean {
        if (!current()) return true
        if (reason == FinanceFailure.MissingSession || reason == FinanceFailure.SessionExpired) {
            mutable.value = InlineCategoryState(); onExpired(); return true
        }
        return false
    }

    fun save() {
        if (!editable()) return
        val s = mutable.value
        val name = s.name.trim()
        val problem = when {
            s.color != null && !CategoryColorMath.valid(s.color) -> "Enter a six-digit HEX color."
            name.isEmpty() || name.length > CATEGORY_NAME_MAX || name.any(Char::isISOControl) -> "Use a category name of 1 to 50 characters."
            s.categories.any { it.categoryId != s.existing?.categoryId && it.type == s.type && categoryNamesMatch(it.name, name) } -> "A category of this type already has that name."
            else -> null
        }
        if (problem != null) { mutable.value = s.copy(message = problem, kind = FeedbackKind.Error); return }
        mutable.value = s.copy(saving = true, message = null)
        job = viewModelScope.launch {
            val draft = CategoryDraft(name, s.type, s.color, s.existing?.isActive ?: true, s.iconKey, s.existing == null || s.iconChanged)
            val result = try { s.existing?.let { writes.update(it.categoryId, draft) } ?: writes.create(draft) }
                catch (cancelled: CancellationException) { throw cancelled }
                catch (_: Exception) { FinanceResult.Failure(FinanceFailure.Unavailable) }
            if (!current()) return@launch
            when (result) {
                is FinanceResult.Success -> {
                    val saved = result.value
                    if (saved.type != s.type || (s.existing != null && saved.categoryId != s.existing.categoryId) || saved.isSystemDefault) {
                        unknown(); return@launch
                    }
                    // Refresh every page, then merge the confirmed item even if the refresh fails.
                    val refreshed = readAllCategories(reads)
                    if (refreshed is FinanceResult.Failure && sessionFailure(refreshed.reason)) return@launch
                    if (!current()) return@launch
                    val all = (refreshed as? FinanceResult.Success)?.value ?: s.categories
                    val confirmed = all.filterNot { it.categoryId == saved.categoryId } + saved
                    // Reuse the account-scoped Room category cache so this category is available to later offline drafts.
                    try { onCatalogConfirmed(confirmed) }
                    catch (cancelled: CancellationException) { throw cancelled }
                    catch (_: Exception) { /* A local cache failure cannot undo a confirmed server category write. */ }
                    if (!current()) return@launch
                    mutable.value = mutable.value.copy(saving = false, saved = saved,
                        categories = confirmed,
                        message = "Category saved.", kind = FeedbackKind.Success)
                }
                is FinanceResult.Failure -> {
                    if (sessionFailure(result.reason)) return@launch
                    if (result.reason in listOf(FinanceFailure.Timeout, FinanceFailure.InvalidResponse, FinanceFailure.Unavailable)) unknown()
                    else mutable.value = mutable.value.copy(saving = false,
                        blocked = result.reason in listOf(FinanceFailure.AccessDenied, FinanceFailure.Conflict),
                        message = "Category was not saved. Check the name and permissions. Cancel and reopen to refresh.", kind = FeedbackKind.Error)
                }
            }
        }
    }
    private fun unknown() { mutable.value = mutable.value.copy(saving = false, blocked = true, kind = FeedbackKind.Warning,
        message = "Save outcome is unknown. Cancel and reopen to refresh before trying again. Your financial draft is preserved.") }
}
