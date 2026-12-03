# OWLI final submission handoff

The final stable submission branch is **main**, the default GitHub branch. **dev** remains the integration branch and is synchronized with main for this release. The owner explicitly approved the final release on 3 December 2026.

The verified implementation baseline is `5f34e8f1c5d717ba2b7f1bc04c6b4c03bc770039`, integrating [PR #43](https://github.com/andreamaglalang/PersonalFinancePlatform/pull/43). Its [.NET, Android and SQL/worker CI passed](https://github.com/andreamaglalang/PersonalFinancePlatform/actions/runs/47124161701). The release adds documentation/CI-trigger updates only; application code, migrations and private configuration are unchanged. Main advances by fast-forward, preserving history.

Use [submission closeout](audits/SUBMISSION_CLOSEOUT.md) for verification details. Record the final identical main/dev commit and its hosted runs from the release pull request and final delivery report; a branch name alone is not a package identity. Earlier references to `ec73858` and `8f33b58` remain historical snapshots.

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

The owner reports development and presentation complete and has approved repository corrections, verification, integration into dev and the final fast-forward release to main. This release authorization does not change operational databases, signing credentials or deployed services.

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

1. Record the identical main/dev release commit and successful hosted .NET, SQL/worker and Android jobs. Clone main for submission and reproduction.
2. Follow [developer setup](DEVELOPER_SETUP.md) on a fresh environment using private settings and trusted HTTPS.
3. Verify target database identity, seven EF migrations and a tested recovery plan. Never reset or blindly migrate an existing financial catalog.
4. Start API and MVC, register a synthetic member and smoke-test login, categories, expense/budget/goal/bill/report flows, notifications and cross-client refresh.
5. Verify Android offline creation/reconnect, account isolation and same-key upgrade on dedicated test devices without clearing intended data.
6. Configure the independent worker with separate storage; verify one processor and the three Manila schedules before operational cutover.
7. Follow [production deployment](../deployment/README.md) for signing, TLS, backups, migration bundles and rollback. Exchange actual credentials privately.
8. Preserve the released source and recovery worktrees. Any later release update requires new explicit owner approval.

## Documentation

[Architecture](developer-guide/ARCHITECTURE.md), [API/client contracts](backend-integration.md), [verification commands](developer-guide/VERIFICATION.md), [category upgrade](CATEGORY_CUSTOMIZATION.md), [notification testing](NOTIFICATION_TESTING.md), and [original source consolidation](handoff/SOURCE_MAP.md).
