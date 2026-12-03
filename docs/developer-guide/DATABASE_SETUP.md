# Database setup and migration safety

The API and independent worker use one shared financial database through EF Core. Hangfire scheduler state uses a separate database. MVC has no database credentials; Android uses Room locally and the API remotely.

Configure private settings using [developer setup](../DEVELOPER_SETUP.md). Never commit database files, exports, backups, connection strings or real financial records.

## Current EF migrations

| Order | Migration |
| --- | --- |
| 1 | 20261031023901_InitialFinanceSchema |
| 2 | 20261031115500_AddCategoryNameUniqueness |
| 3 | 20261103141326_AddSavingsGoalContributionLedgerAndRowVersions |
| 4 | 20261107054048_AddBillPaymentReceiptsAndGuards |
| 5 | 20261123100000_UsePhilippineLocalBillPaymentDates |
| 6 | 20261128102603_RetainDeletedTransactionIdentities |
| 7 | 20261201144416_PersistCategoryIconCustomization |

Migration four has preconditions for recurring-bill data. Migration seven adds category appearance storage/acknowledgment. Review generated SQL and target data before any upgrade; do not bypass a guard. Preserve migration history and financial ledgers.

## Fresh isolated development catalog

1. Select an empty, dedicated development/test catalog on your SQL Server. Verify server/catalog identity and private connection configuration before running EF.
2. Restore the pinned EF tool: `dotnet tool restore`.
3. Generate the full script for review without applying it:

```sh
dotnet ef migrations script 0 20261201144416_PersistCategoryIconCustomization --idempotent --project PersonalFinance.Infrastructure --startup-project PersonalFinance.Api --output artifacts/fresh-development.sql
```

Create the ignored output directory first if necessary. The generated script is for review only;
the deployment rehearsal documented SQL Server compilation problems when these guarded migrations
were applied as raw scripts. Do not apply it through sqlcmd/SSMS. After confirming the target is
your new empty catalog, use the explicitly targeted EF command below or the reviewed migration
bundle described in [deployment](../../deployment/README.md):

```sh
dotnet ef database update 20261201144416_PersistCategoryIconCustomization --project PersonalFinance.Infrastructure --startup-project PersonalFinance.Api
```

These commands use API configuration. Stop if it points at an existing/shared financial database. Do not use the fresh-catalog procedure as an operational upgrade recipe.

4. Read `__EFMigrationsHistory` on that verified target and confirm all seven entries. Register a synthetic member through the app. Administrator provisioning is a separate explicit operation; see [backend setup](BACKEND_SETUP.md).

For existing/production databases, follow [deployment backup/migration/rollback procedures](../../deployment/README.md), inspect existing records and rehearse restore. Migration success is not proof of correct operational target selection.

## Test targets

[SQL integration harnesses](VERIFICATION.md) accept a server connection to master and create/drop only uniquely named disposable catalogs. They do not require or alter operational finance/Hangfire databases. CI uses a throwaway SQL Server container.

Android Room schema four uses explicit upgrade paths from earlier versions; there is no destructive fallback. See [category customization](../CATEGORY_CUSTOMIZATION.md). Preserve local pending records and signing identity during upgrades.
