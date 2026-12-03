# OWLI MVC Member and Administrator portal

The ASP.NET Core 10 website provides Member financial screens and role-protected
Administrator pages. It calls the shared API over HTTPS and has no direct financial
database access. Clone the stable submission from main; dev remains the integration branch.

Use [MVC setup](../docs/developer-guide/MVC_SETUP.md) and
[persistent developer setup](../docs/DEVELOPER_SETUP.md) for private configuration,
trusted HTTPS and startup. API tokens remain server-side; the browser uses a secure,
HttpOnly cookie. Sessions are in process and require sign-in again after restart.

Member screens cover transactions, categories, budgets, savings goals/contributions,
bills/payments, currency conversion, reports, notifications and account management.
Administrator budgets/reports remain own-account scoped; shared default categories
are role-protected. Cross-user administration is not implemented.

Expired mutation challenges return through login to a navigable landing page without
replaying a write. Run the [MVC verification harness](../docs/developer-guide/VERIFICATION.md)
for rendering, authorization, session recovery and financial form contracts.

See [final handoff](../docs/FINAL_HANDOFF.md) for release evidence and remaining limits.
