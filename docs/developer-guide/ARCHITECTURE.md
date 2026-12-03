# OWLI architecture

```text
Android (Compose + Room)       MVC Member / Administrator
       | HTTPS + JWT                 | HTTPS + JWT
       +------------------+----------+
                          |
                 ASP.NET Core Web API
                          |
                Infrastructure services
                Domain financial policies
                          |
                  EF Core / SQL Server
                Shared financial database
                          ^
                          |
              Independent Hangfire worker
                          |
              Separate Hangfire SQL storage

API financial services ---- HTTPS ---- Frankfurter reference rates
```

| Project | Responsibility |
| --- | --- |
| PersonalFinance.Domain | Entities, financial policies/calculations and shared category catalog |
| PersonalFinance.Infrastructure | EF mappings/migrations, Identity, financial services, FX and shared jobs |
| PersonalFinance.Api | HTTPS endpoints, JWT, ownership/roles, validation and safe errors; no Hangfire processor |
| PersonalFinance.AdminMvc | Member/Administrator pages; secure cookies and server-side in-process token sessions |
| android | Compose screens, secure sessions, account-scoped Room schema four and durable pending creations |
| PersonalFinance.Worker | Independent console/Generic Host, Hangfire processing and recurring registration |
| shared/category-customization | Canonical icon/color catalog for generated client/domain representations |

Financial services preserve decimal precision, historical FX snapshots, ownership even for administrators, atomic ledgers, payment receipts, idempotency and row-version concurrency. Seven ordered EF migrations implement the current SQL model; Room upgrades are explicit, with no destructive fallback.

| Worker job | Schedule, Asia/Manila |
| --- | --- |
| Bill reminders | Daily 07:00 |
| Budget threshold alerts | Hourly |
| Previous-month summaries | Day 1 at 00:30 |

Only the independent worker processes the selected FinanceJobs family. API-only startup does not execute scheduled jobs; development worker activation is disabled by default.

MVC sessions are lost on restart. Expired mutation challenges discard their return address, so login lands on a navigable page without replaying a financial write. GET/HEAD navigation retains its destination.

Android offline support covers durable creation/retry and history, not complete offline edit/delete or closed-app synchronization. Both clients observe shared data through refresh/navigation/foreground behavior rather than realtime push.

See [setup](../DEVELOPER_SETUP.md), [contracts](../backend-integration.md), [requirements](REQUIREMENTS_STATUS.md) and [deployment](../../deployment/README.md).
