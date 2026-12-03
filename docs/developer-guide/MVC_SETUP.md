# MVC setup

PersonalFinance.AdminMvc contains Member and Administrator pages and calls the API over HTTPS. It has no direct financial database access and does not need SQL credentials or the JWT signing key.

Follow [developer setup](../DEVELOPER_SETUP.md) to import the MVC private configuration example once and trust the local API certificate. BackendApi:BaseUrl is an absolute HTTPS origin, normally https://localhost:7027. The project has a stable UserSecretsId; environment variables override stored settings.

```sh
dotnet run --project PersonalFinance.Api
# In another terminal:
dotnet run --project PersonalFinance.AdminMvc
```

Open https://localhost:62978. Register a member at /Account/Register, then sign in at /Account/Login. User and Administrator roles land in their respective areas. Provision administrators separately using [backend setup](BACKEND_SETUP.md).

Cookies remain secure/HttpOnly and tokens remain server-side. Sessions are in process and lost on restart. Expired mutation challenges discard the save destination before login; the user lands on a navigable page and must review before retrying an unconfirmed write. Safe page navigation keeps its return destination.

Administrator budgets/reports concern the administrator's own financial account. Cross-user administration is not implemented. Run the [MVC regression harness](VERIFICATION.md) for authorization, forms, rendering, renewal and session-recovery checks.
