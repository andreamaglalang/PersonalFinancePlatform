# OWLI — Personal Finance Platform

OWLI brings personal finance to Android and the web through one ASP.NET Core API and SQL Server database. It supports income and expenses, budgets, savings goals, recurring bills, reports, currency conversion and financial notifications.

The final stable submission branch is **`main`**, also the default GitHub branch. `dev` is the development/integration branch and is synchronized with `main` for this release. Future release updates require explicit owner approval.

## Applications

| Component | Technology | Purpose |
| --- | --- | --- |
| Android | Kotlin, Jetpack Compose, Room | Personal finance, local history, offline creation and synchronization |
| Web | ASP.NET Core MVC | Member portal and role-protected administrator pages |
| API | ASP.NET Core 10, Identity, JWT | Shared authentication, validation, ownership and financial operations |
| Persistence | EF Core 10, SQL Server | Financial records, ledgers, concurrency and historical exchange rates |
| Worker | .NET 10 console host, Hangfire | Bill reminders, budget alerts and monthly summaries |
| Exchange rates | Frankfurter HTTPS API | Reference rates and historical conversion snapshots |

The worker runs independently of the API with separate Hangfire storage. Financial results remain in the shared finance database.

## Get started

Install .NET SDK 10 and SQL Server. Android development also needs Android Studio, Java 17, Android SDK 36 and Build Tools 36.0.0.

```sh
git clone --branch main https://github.com/andreamaglalang/PersonalFinancePlatform.git OWLI
cd OWLI
dotnet build PersonalFinancePlatform.slnx
```

Follow [developer setup](docs/DEVELOPER_SETUP.md) for a fresh database, private configuration, local HTTPS and Android setup. Then start the API and MVC in separate terminals:

```sh
dotnet run --project PersonalFinance.Api
dotnet run --project PersonalFinance.AdminMvc
```

Open the MVC HTTPS address printed at startup. Keep passwords, signing keys, certificates, connection strings, databases and real financial data outside Git.

## Verify

```powershell
dotnet build PersonalFinancePlatform.slnx
./tools/Test-Handoff.ps1
```

These executable harnesses require `dotnet run`; `dotnet test` alone does not execute them. See [verification](docs/developer-guide/VERIFICATION.md) for individual commands and disposable SQL checks. From `android/`:

```sh
./gradlew assembleDebug testDebugUnitTest testReleaseUnitTest lintDebug lintRelease compileDebugAndroidTestKotlin
```

Use `gradlew.bat` on Windows. Compilation of instrumentation sources does not execute device tests.

## Documentation

- [Documentation index](docs/README.md)
- [Architecture](docs/developer-guide/ARCHITECTURE.md)
- [MOBDEV and ELECT3 requirements](docs/developer-guide/REQUIREMENTS_STATUS.md)
- [Final handoff](docs/FINAL_HANDOFF.md) and [submission closeout](docs/audits/SUBMISSION_CLOSEOUT.md)
- [Deployment, backups, rollback and Android signing](deployment/README.md)
- [API/client contracts](docs/backend-integration.md)
- [Category customization and schema upgrades](docs/CATEGORY_CUSTOMIZATION.md)

Administrator budgets/reports cover the signed-in administrator's own account. Android supports durable offline creation/retry and history; full offline edit/delete and closed-app synchronization are outside its implemented boundary. Notifications refresh through the clients rather than push, email or SMS.

## Attribution

OWLI was developed for the MOBDEV/ELECT3 academic project. Preserve author history and course-required assistance disclosures. Plus Jakarta Sans uses the SIL Open Font License; copies accompany the [web font](PersonalFinance.AdminMvc/wwwroot/fonts/PlusJakartaSans-OFL.txt) and [Android font](android/app/src/main/assets/licenses/plus_jakarta_sans_ofl.txt). Frankfurter provides reference exchange-rate data, not executable market quotes.
