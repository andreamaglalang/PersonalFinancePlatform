# Build and regression verification

From the root, run `dotnet build PersonalFinancePlatform.slnx` with .NET SDK 10.

PowerShell: `./tools/Test-Handoff.ps1`. The script invokes these executable harnesses; alternatively run each with `dotnet run --project tests/PersonalFinance.<name>`:

- FinanceTests
- AuthenticationTests
- ApiSecurityTests
- CategoryUniquenessTests
- SchemaValidation
- AdminProvisioningTests
- AdminMvc.UiTests
- SqlIntegrationTests
- HangfireTests

`dotnet test` alone does not execute these harnesses. Clear `OWLI_SQL_TEST_SERVER` for offline-only verification.

## Disposable SQL

Configure `OWLI_SQL_TEST_SERVER` with an approved local/disposable SQL Server connection to `master`, then run SqlIntegrationTests and HangfireTests. The harnesses create/drop only uniquely prefixed test catalogs. Never supply operational finance/Hangfire catalogs or print credentials. Hosted CI uses an ephemeral SQL Server container.

## Android

Install Java 17, SDK 36 and Build Tools 36.0.0. From `android/`:

```sh
./gradlew assembleDebug assembleRelease testDebugUnitTest testReleaseUnitTest lintDebug lintRelease compileDebugAndroidTestKotlin --no-daemon
```

Windows uses `gradlew.bat`. A locally assembled release APK is not a production-signed artifact. Follow [deployment](../../deployment/README.md) for release endpoint/signing/version inputs.

Device tests require an approved test device/emulator and synthetic accounts. Do not uninstall or clear an application containing intended financial data. Instrumentation-source compilation is not device execution.

## Category checks

```sh
node tests/PersonalFinance.AdminMvc.UiTests/category-customization.test.cjs
node tests/PersonalFinance.AdminMvc.UiTests/category-customization-browser.cjs
python tools/test-room-category-migration.py
```

The browser check needs its browser dependency; see [category customization](../CATEGORY_CUSTOMIZATION.md).

The [hosted workflow](../../.github/workflows/handoff.yml) runs .NET, SQL/worker and Android jobs. Associate actual conclusions with the exact commit. See [closeout evidence](../audits/SUBMISSION_CLOSEOUT.md); historical counts do not certify later revisions.
