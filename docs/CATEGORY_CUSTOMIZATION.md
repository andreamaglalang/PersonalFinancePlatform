# Unified category customization

This enhancement is based on `dev` commit `42eea46`. It preserves the prior semantic
feedback and inline category management improvements. Follow `DEVELOPER_SETUP.md`,
`PHASE9_CORRECTIONS.md` and `DEVELOPMENT_WORKFLOW.md` for local setup and integration.
This document does not authorize operational activation or migration.

## Shared presentation

The canonical source is `shared/category-customization/catalog.json`: 44 Android
vector icons, their identifiers, English labels and order, automatic suggestion
rules, and 16 preset colors. MVC uses generated SVG symbols from the same vector
paths, including fills, alpha and group transforms. Android retains the existing
vector resources. Unsupported stored identifiers render an automatic fallback.

Run `python tools/generate-category-customization.py --check` to verify generated
adapters, artwork and labels. To intentionally update the reviewed manifest, run
the generator without `--check`, review all generated changes and test both clients.
No external icon or color-picker dependency is required.

Dedicated Member, administrator and inline MVC editors share the icon/color
component. Android dedicated and inline editors share Compose fields. Name and
type precede icons, preset colors, HSL/custom HEX controls and the live preview.
Icon changes never change category IDs, ownership, financial relationships or
parent financial drafts. Deletion/deactivation remains in dedicated management.
New names update automatic suggestions; manual icons and colors survive renaming.
Category colors are separate from semantic success/error/warning/info feedback.

## API and persistence contract

Existing category responses add nullable `iconKey`. Existing POST/PUT contracts
accept it optionally. Omitting it preserves the stored icon on update. A supported
identifier selects a manual icon; explicit `null` restores automatic mode.
Identifiers are case-sensitive members of the 44-icon catalog. HTML, arbitrary
resource names, internal markers and unknown identifiers are rejected on writes.
Older clients can continue reading responses and sending their original requests.
New clients require the updated API to save customization; they must not report
an old API response as a successful icon save.

EF migration `20261201144416_PersistCategoryIconCustomization` is migration seven.
It adds nullable `Categories.IconKey` (`nvarchar(16)`) and a check constraint.
Existing accounts, category identities, colors, relationships and financial tables
are unchanged. Existing rows start NULL. The internal `~auto` value distinguishes
an explicit automatic choice from a legacy unset preference; it is always exposed
as JSON null and is never a selectable/public icon identifier.

## Legacy Android icon reconciliation

Device preferences remain under their existing account-scoped keys. The category
management screen offers **Sync device icon choices** when valid, unacknowledged
personal choices exist. Nothing is imported silently. Original choices are retained.

The existing member PUT route accepts `X-OWLI-Icon-Import: if-empty` for this explicit
action. Under the existing financial/category locks it fills only a raw NULL icon.
It ignores stale submitted name, type, activation and color values. Existing manual
and explicit automatic server preferences win, including during concurrent imports.
Repeated requests are idempotent. Shared/protected/other-account categories retain
their existing authorization rules. A definitive response records an account-scoped
acknowledgment; transport failure or session change retains the local choice for
safe retry. API capability is checked before import. Normal icon saves acknowledge
the legacy choice without deleting its original value.

## Android offline compatibility

Room schema four adds nullable `local_categories.iconKey` through explicit
`MIGRATION_3_4`. Migration paths 1→2→3→4 remain registered. There is no destructive
fallback. Transaction history, pending transaction ClientIds, sync states and
pending contribution/payment requests are untouched. Cached server icons and colors
remain available offline. Category creation/editing itself requires the API;
connectivity failure preserves the unsaved parent financial draft.

Account-scoped appearance metadata refreshes at session start, app resume and
confirmed category/preference changes. MVC reloads current category metadata on
page requests. A separate client must refresh/resume to observe a change; there is
no new realtime push contract. Custom colors apply to category charts as well as
transaction, budget and bill presentation; financial status colors remain semantic.

## Focused verification

Use the existing .NET finance, SQL integration and MVC harnesses. SQL integration
requires an explicitly approved master target in `OWLI_SQL_TEST_SERVER`; its guard
creates/migrates/drops only unique `PersonalFinanceSqlTests_*` catalogs. Never pass
`PersonalFinanceDb` or `OWLI_Hangfire` to the test harness.

Additional checks:

```text
node tests/PersonalFinance.AdminMvc.UiTests/category-customization.test.cjs
node tests/PersonalFinance.AdminMvc.UiTests/category-customization-browser.cjs
python tools/test-room-category-migration.py
python tools/generate-category-customization.py --check
```

The browser check uses synthetic data and a separate headless Chrome profile;
it does not access the running apps. SQLite verification compares exported Room
schemas and preserved synthetic values. It is not a physical Room-open test.
Use the documented Gradle/JDK/SDK setup for unit tests, lint and debug assembly.
Reuse the verified public localhost certificate and existing debug signer.

## Coordinated local activation — separate approval required

1. Pin the accepted stable release commit on `main`, synchronized with `dev` for this
   release, and verify its .NET, SQL/worker and Android CI. The category implementation
   is already integrated; operational activation still requires target-specific approval.
2. Pin the approved merged commit. Preserve operational configuration, signing key,
   certificates, accounts and running version. Keep Cloudflared stopped and worker
   disabled. Inspect/reconcile pending Android operations using supported sync only.
3. Approve an exact-target fresh finance backup and verify it. Rehearse migration
   seven against a restored copy of that backup, retaining the backup and rehearsal.
   The existing generic disposable tests do not replace this target-specific gate.
4. In a coordinated local maintenance window stop approved API/MVC writers only;
   confirm no worker writes. Apply only migration seven to the verified finance
   target after separate migration approval. Do not change Hangfire storage.
5. Start the matching API and MVC builds in Development using existing user secrets
   and certificates. Verify health, login, category reads and existing financial
   totals before accepting writes. Keep API-hosted Hangfire disabled.
6. Verify the combined APK signer/package/version and installed predecessor; ensure
   pending local operations are reconciled or safely retained. Restore ADB reverse
   7027. Install only with separate approval using a data-preserving `adb install -r`.
   Never uninstall, clear data or use a destructive Room fallback.
7. Verify physical Room 3→4 open, preserved transaction/category counts and pending
   identities, API connectivity, no crashes, all 44 icons, 16 colors, HSL/HEX controls,
   renaming, dedicated/inline drafts and Android↔MVC persistence. Review device icon
   import explicitly. Keep financial test writes limited to separately approved
   acceptance records; do not alter existing records for demonstration.

## Recovery

Prefer a forward correction or a known-compatible application rollback with the
additive column retained. Do not routinely execute Down: it drops icon preferences
and the explicit-auto/import distinction. It does not delete financial rows, but
loses customization data. Never replace the live database with a stale backup
after new financial writes. Retain/reconcile all post-backup records before any
approved restore. Do not downgrade an Android installation after Room has opened
schema four; retain data and fix forward with a compatible signed APK.
