# OWLI final submission handoff

This guide describes the submission integration source on **dev**. The closeout began from `8f33b5814d19f3f9535142e76674d9aa29bebf2e` (PR #42). Phase 9 fixes, semantic feedback/inline categories and unified category customization are already integrated. Earlier references to `ec73858` remain historical verification snapshots.

Use [submission closeout](audits/SUBMISSION_CLOSEOUT.md) for fresh results and exact integration evidence. The definitive package identity is the commit selected from dev after its hosted checks pass, not a moving branch name. Main remains untouched pending explicit owner release approval.

## Implemented scope and academic coverage

[Requirements status](developer-guide/REQUIREMENTS_STATUS.md) maps MOBDEV and ELECT3 to the implementation. [Academic traceability](audits/OWLI_Academic_Traceability.md) preserves detailed A1–A16 and N1–N8 evidence.

- Shared API/database, accounts, ownership/roles, persistent Android sessions, refresh/logout and profile/password changes.
- Income/expense operations, historical FX, currency preferences, idempotency and version conflict protection.
- Personal/shared categories, monthly budgets, savings contributions/ledger, recurring bills and recorded payments.
- API-backed reports, stored summaries and shared notification/read state.
- Android Room history and durable offline creation/retry.
- MVC Member parity and role-protected Administrator pages.
- Independent Hangfire console worker and dedicated scheduler storage.
- Shared category icons/colors, SQL migration seven and explicit Room schema-four upgrades.
- Expired MVC mutation challenges return through login to a navigable landing page without replaying the write.

## Verification and owner acceptance

Fresh closeout results are in [the report](audits/SUBMISSION_CLOSEOUT.md). Historical E2E, phone and worker evidence stays scoped to the date/scenarios actually recorded. No build or offline result certifies production, a release-signed upgrade or a full physical-device matrix.

The owner reports development and presentation complete and has approved repository corrections, verification and integration into dev. This does not authorize release into main or operational changes.

## Historical issues versus remaining limits

Old missing Goals/Bills/Member pages, device-only reports, UTC bill dates, absent independent worker and blanket Android lint blockers are superseded by integrated code and dated acceptance.

Remaining limits:

- Administrator budgets/reports are own-account scoped; cross-user administration remains decision D6.
- MVC sessions are in process and lost on restart; operate the documented single-instance design.
- Android cold category cache requires online loading. Complete offline edit/delete and closed-app synchronization are outside the implemented boundary.
- Remote deletion cache reconciliation may require client refresh.
- Notifications are pulled on navigation/refresh/foreground, not pushed or sent by email/SMS.
- Broad phone/tablet, spoken accessibility and release-to-release signed upgrade coverage retain their stated manual checks.
- Input-policy differences are described in the [input audit](audits/OWLI_Input_Validation_Audit.md).
- Operational database identity, backup/restore rehearsal, migration review, public HTTPS origin and release-signing custody are receiving-team responsibilities.

## Final receiving-team handoff checklist

1. Record the selected dev commit and successful hosted .NET, SQL/worker and Android jobs.
2. Follow [developer setup](DEVELOPER_SETUP.md) on a fresh environment using private settings and trusted HTTPS.
3. Verify target database identity, seven EF migrations and a tested recovery plan. Never reset or blindly migrate an existing financial catalog.
4. Start API and MVC, register a synthetic member and smoke-test login, categories, expense/budget/goal/bill/report flows, notifications and cross-client refresh.
5. Verify Android offline creation/reconnect, account isolation and same-key upgrade on dedicated test devices without clearing intended data.
6. Configure the independent worker with separate storage; verify one processor and the three Manila schedules before operational cutover.
7. Follow [production deployment](../deployment/README.md) for signing, TLS, backups, migration bundles and rollback. Exchange actual credentials privately.
8. Obtain explicit owner approval before merging the verified release into main.

## Documentation

[Architecture](developer-guide/ARCHITECTURE.md), [API/client contracts](backend-integration.md), [verification commands](developer-guide/VERIFICATION.md), [category upgrade](CATEGORY_CUSTOMIZATION.md), [notification testing](NOTIFICATION_TESTING.md), and [original source consolidation](handoff/SOURCE_MAP.md).
