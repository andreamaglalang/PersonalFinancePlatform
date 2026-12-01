# Inline category management

Local UI enhancement on top of approved dev `5342a236`; the semantic feedback
correction remains a separate preceding commit. This document does not authorize
publication, application restarts, installations or worker activation.

## Supported forms

| Platform | Forms | Actions |
| --- | --- | --- |
| MVC Member | Transaction add/edit, income and expense | Add and edit personal category |
| MVC Member | Budget create, recurring bill create/edit | Add and edit personal expense category |
| MVC Member | Budget edit | Edit personal category metadata; keep the budget's category ID |
| MVC Administrator | Budget create/edit | Add/edit shared default expense categories; edit only on an existing budget |
| Android | Transaction add/edit, income and expense | Add and edit personal category |
| Android | Budget create, recurring bill create/edit | Add and edit personal expense category |
| Android | Budget detail/edit | Edit personal category metadata; no budget reassignment |

Goals, savings contributions and bill payments do not accept a new category;
report filters are read-only. Dedicated category management retains deletion,
activation, icon/order customization and administrator functionality.

## Behavior and boundaries

- Child dialogs keep the parent financial form mounted. Cancel, validation and
  connection failures do not reset amount, date, currency, description, schedule,
  limits, transaction identity or concurrency version.
- A confirmed creation selects its returned ID; confirmed edits keep that ID.
  Refresh reads all pages. A failed refresh retains the confirmed category.
- Names are trimmed and validated against the existing same-type duplicate rule.
  Types are fixed in the inline editor. Existing activation state is retained.
- MVC uses an authenticated same-origin presentation gateway, server-side tokens
  and antiforgery. Member/shared ownership rules still come from the existing API.
  Administrator writes additionally require the administrator role. Edits compare
  the original name/color/type with a fresh read before forwarding a write.
- Android scopes its editor to the authenticated session, drops late results
  after account changes and merges confirmed categories into that account's
  existing Room category cache. Existing offline transaction storage and sync are
  unchanged. Category mutations themselves are online-only and are never queued.
- Writes are single-flight. Uncertain outcomes block resubmission until the user
  cancels and reopens to refresh/reconcile. MVC requests have a bounded timeout.
  The existing API has no category idempotency key or atomic concurrency token;
  these UI safeguards do not add either guarantee to the backend.
- Existing budget update contracts cannot reassign category IDs. Inline editing
  changes category metadata only. Shared defaults remain protected in member UI.
- Feedback uses the preceding semantic correction: confirmed success green,
  errors red, uncertain outcomes amber, loading/information blue. Purple branding
  and existing layouts remain intact.

## Focused verification

From the repository root:

```powershell
dotnet run --project tests/PersonalFinance.AdminMvc.UiTests --no-restore
node tests/PersonalFinance.AdminMvc.UiTests/inline-categories.test.cjs
dotnet build PersonalFinance.AdminMvc/PersonalFinance.AdminMvc.csproj -c Release --no-restore
```

Android uses the existing documented SDK, Java 17, local debug certificate
configuration and signing materials; see [developer setup](DEVELOPER_SETUP.md).
Run the focused category, transaction edit, cached/offline category, budget and
semantic-feedback JVM suites, `assembleDebug`, `compileDebugAndroidTestKotlin`
and `lintDebug`, with `-Pandroid.injected.testOnly=false` for the installable
debug APK. No physical device is needed for compilation or JVM tests.

Manual acceptance still requires an approved MVC restart and a connected device:
create/edit/cancel in each parent form, retain unsaved fields, attempt protected
and duplicate categories, simulate unavailable connectivity and uncertain saves,
verify later offline recording using a newly created category, and confirm the
same category names/IDs in both clients. Use authorized disposable records or
an isolated acceptance database rather than unapproved operational writes.

## Integration and local activation

Review the two logical commits, then request permission before publication and a
PR into `dev` using [the workflow](DEVELOPMENT_WORKFLOW.md). Require configured
CI/reviews before merging. No database migration or API contract change is
needed. After approval, rebuild/activate MVC from the exact integrated commit
while preserving local secrets; leave the existing API running if compatible.
Restarting MVC expires its in-memory sessions, so expect to log in again.

Before a separately approved Android in-place debug upgrade, compare the actual
installed package, signer and version, and reconcile pending Room transactions.
Keep app data; do not uninstall or clear storage. Recheck the documented ADB
reverse mapping and localhost certificate. A matching archived signer alone is
not current-device verification. Worker activation is a separate operation;
keep Cloudflared stopped throughout local Development testing.
