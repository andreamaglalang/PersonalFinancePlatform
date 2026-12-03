# OWLI product requirements

OWLI is the Personal Finance and Budget Monitoring Platform for the MOBDEV/ELECT3 academic project. Retain the shared .NET 10 API, EF Core/SQL Server, MVC Member/Administrator site, Kotlin/Compose/Room Android client, Frankfurter FX integration and independent Hangfire console worker.

## Approved capabilities

| Area | Required behavior |
| --- | --- |
| Personal finance | Income/expense recording and history, categories, budgets/validation, savings goals/contributions, recurring bills/payments, reports, currency preferences and notifications |
| Android | Secure sessions/API, account-scoped Room history, durable offline creation, explicit pending/rejected/confirmed states, retry and conflict handling |
| MVC Member | Web counterpart of Android using the same accounts, API, data and financial rules |
| MVC Administrator | Role-protected budget/category administration and financial reports; budgets/reports remain own-account scoped |
| Shared backend | Validation, ownership, authorization, persistence, transactions, concurrency, compatible contracts and bidirectional client refresh/sync |
| Currency | Frankfurter reference rates and preferences, historical transaction-rate snapshots, decimal precision and unavailable-rate handling |
| Background processing | Separate independently executable .NET console/Generic Host; API must not host a processing server or recurring registration |
| Jobs | Bill reminders daily 07:00, budget alerts hourly, previous-month summaries day 1 at 00:30, all Asia/Manila; dedicated Hangfire storage |
| Interface | Preserve OWLI branding, reusable Razor/Compose components, responsive/accessibility behavior and loading/empty/error/offline/sync/success states |

## Financial invariants

Preserve authentication, authorization, account isolation, monetary precision/rounding, historical FX accuracy, atomicity, idempotency, concurrency, contribution ledgers, payment receipts, budget transitions, report accuracy and offline recovery. Do not reset financial databases or remove guards to make a test pass.

Use synthetic data and approved disposable targets for mutation tests. Keep private configuration, credentials, certificates, records and backups outside Git. Preserve attribution and follow the academic project's actual assistance/contribution rules without inventing institutional policy.

## Acceptance and boundaries

A build alone is insufficient. Record relevant unit, SQL, API, rendered-client, cross-client, worker and device evidence with actual PASS / FAIL / BLOCKED / NOT TESTED status. Dated evidence does not automatically certify a later commit.

Cross-user administrator budgets/reports remain decision D6. Full offline edit/delete, closed-app synchronization, realtime push, email/SMS, new administrative scope and architectural expansion are not added by closeout. Production activation, signing and migration/restore verification remain operational responsibilities.

See [requirements coverage](docs/developer-guide/REQUIREMENTS_STATUS.md), [contracts](docs/backend-integration.md), [final handoff](docs/FINAL_HANDOFF.md) and [submission closeout](docs/audits/SUBMISSION_CLOSEOUT.md). Main is the owner-approved final stable submission branch. Development integrates through dev, synchronized with main for this release; future releases require explicit owner approval.
