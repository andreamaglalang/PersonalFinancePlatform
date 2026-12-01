# Inline category management

> Sources: Owner's inline category requirements and focused implementation, 2026-12-01
> Raw: [Verification snapshot](../../raw/owli/2026-12-01-inline-categories.md)
> Updated: 2026-12-01

MVC and Android financial forms use reusable child dialogs without replacing the
parent financial draft. Confirmed creates select the server identity; edits keep
that identity. Existing category endpoints enforce ownership, protected defaults,
same-type names and activation rules. Deletion remains in dedicated management.

MVC adds an authenticated antiforgery presentation gateway, not a financial API
contract. Android keeps the session-bound parent ViewModel and merges confirmed
categories into the existing per-account Room category cache. Category mutations
are online-only; existing offline financial recording/synchronization is unchanged.

Uncertain save outcomes require refresh/reconciliation before another write.
The API still has no category idempotency or atomic concurrency token. Budget
updates retain their category ID, so only metadata editing is offered there.
Shared categories remain administrator-managed. Semantic feedback uses the
[shared severity conventions](semantic-feedback.md).

Focused fake-API/JVM/browser-module checks and compilation are verified; device
execution and live operational cross-platform writes are not tested. See
[implementation and acceptance](../../../INLINE_CATEGORY_MANAGEMENT.md) for the
supported forms, commands and approval-gated integration/activation sequence.
