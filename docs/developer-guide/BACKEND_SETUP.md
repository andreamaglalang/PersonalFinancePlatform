# Backend setup

The shared backend targets .NET 10 and SQL Server through EF Core/Identity. Follow [developer setup](../DEVELOPER_SETUP.md) for private API settings and trusted HTTPS, and [database setup](DATABASE_SETUP.md) for all seven migrations on a verified fresh target.

```sh
dotnet build PersonalFinancePlatform.slnx
dotnet run --project PersonalFinance.Api
```

The HTTPS launch profile uses https://localhost:7027 and Development user secrets. Keep JWT signing material and SQL credentials private; preserve existing keys/configuration instead of regenerating them during normal startup.

Register synthetic members through MVC/Android. The administrator provisioning tool is a separate explicit operation:

```sh
dotnet run --project tools/PersonalFinance.AdminProvisioning
```

Read its prompts/guards and verify the configured target before creating an administrator. Never promote/reset an existing account or publish real credentials as part of routine verification.

Provisioning requires an interactive Development console and accepts only Windows-authenticated LocalDB / PersonalFinanceDb or a disposable OWLI_Runtime_* catalog. The launch profile supplies Development; the tool reads private API configuration. An arbitrary production catalog is intentionally rejected.

The API has no Hangfire processing server. Use [worker configuration](../worker-config/README.md) for the independent worker; development startup is disabled by default. [Contracts](../backend-integration.md) document endpoints and failure behavior. [Verification](VERIFICATION.md) describes offline and disposable SQL harnesses.
