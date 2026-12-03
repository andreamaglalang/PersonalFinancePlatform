# MOBDEV and ELECT3 requirements

This is the coverage map for the final stable submission on main, synchronized with dev for this release. Implemented source, historical runtime acceptance and fresh closeout results are distinct. See [closeout evidence](../audits/SUBMISSION_CLOSEOUT.md) and [academic traceability](../audits/OWLI_Academic_Traceability.md).

| Requirement | Implemented coverage | Verification |
| --- | --- | --- |
| MOBDEV: Kotlin expense entry | Compose income/expense forms, categories, dates, currency and validation | Android JVM/device suites |
| MOBDEV: local history | Account-scoped Room history; Pending / Rejected / Synced states | Ledger and explicit Room migration checks |
| MOBDEV: offline-first Room recording | Durable ClientId and pending requests; reconnect/retry | Offline transport tests and dated device acceptance |
| MOBDEV: backend synchronization | Shared authenticated API, account isolation and cross-client data | API/Android/MVC suites and dated E2E |
| ELECT3 MVC: budget administration | Administrator own-account budgets and full Member budget flows | MVC harness / FinanceTests |
| ELECT3 MVC: category management | Shared defaults, personal categories and shared icons/colors | Category uniqueness/customization checks |
| ELECT3 MVC: financial reports | Monthly API-backed reports and stored summaries | Reports services and client tests |
| ELECT3 API: expense recording | Ownership, FX snapshots, idempotency and version-aware mutation | Finance/API/SQL suites |
| ELECT3 API: budget validation | Monthly uniqueness, thresholds and usage | Budget tests and SQL guards |
| ELECT3 API: recurring bills | CRUD, oldest-due payment, receipts and Philippine dates | Finance / SQL tests |
| ELECT3 Hangfire: bill reminders | Independent console worker, daily 07:00 Manila | Worker/job tests and prior runtime evidence |
| ELECT3 Hangfire: monthly summaries | Previous-month snapshots, day 1 at 00:30 Manila | Summary and worker integration tests |
| ELECT3 Hangfire: threshold alerts | Hourly scheduling and deduplication | Budget/job and worker checks |
| External API | Frankfurter HTTPS quotes and historical rate snapshots | FX tests and dated outage acceptance |
| Additional approved scope | Savings/contributions, account management, notifications, Member parity and category customization | Academic A1–A16 / N1–N8 and regression suites |

Administrator budgets/reports remain own-account scoped. Cross-user administration is explicit decision D6 and is not implemented or silently added.

Android offline creation/retry does not imply full offline edit/delete or closed-app synchronization. Instrumentation compilation does not imply device execution. Release-signed upgrades, broad physical-device/accessibility acceptance and production cutover retain their documented manual checks.

The independent worker satisfies the console-worker architecture requirement. Its schedules execute only when correctly configured and enabled. Historical records distinguish scheduled execution from manually triggered jobs.

No original requirement or financial safeguard is removed by this closeout. Fresh results and unavailable checks are reported explicitly.
