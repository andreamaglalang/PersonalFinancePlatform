using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Identity;
using PersonalFinance.Infrastructure;
using PersonalFinance.Infrastructure.Authentication;
using PersonalFinance.Infrastructure.Finance;
using PersonalFinance.Infrastructure.Finance.Contracts;
using PersonalFinance.Infrastructure.Identity;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.SqlIntegrationTests;

// Opt-in real SQL Server checks. Requires OWLI_SQL_TEST_SERVER: a connection to master on an approved
// disposable/local server. The harness creates, migrates and drops its own PersonalFinanceSqlTests_* catalog.
const string Variable = "OWLI_SQL_TEST_SERVER";
var passed = 0; var failed = 0;
void Assert(bool value, string message) { if (!value) throw new Exception(message); }
async Task Check(string name, Func<Task> test)
{
    try { await test(); passed++; Console.WriteLine("PASS " + name); }
    catch (Exception ex) { failed++; Console.WriteLine("FAIL " + name + ": " + ex.GetType().Name + ": " + ex.Message); }
}

// Offline guard checks always run.
await Check("Reject missing server", () => { Assert(DisposableSqlTarget.Reject(null) is not null, "accepted"); return Task.CompletedTask; });
await Check("Reject a finance catalog target", () => { Assert(DisposableSqlTarget.Reject("Server=localhost;Database=PersonalFinanceDb;User ID=x;Password=y") is not null, "accepted"); return Task.CompletedTask; });
await Check("Reject Hangfire catalog target", () => { Assert(DisposableSqlTarget.Reject("Server=localhost;Database=OWLI_Hangfire;User ID=x;Password=y") is not null, "accepted"); return Task.CompletedTask; });
await Check("Reject AttachDbFilename", () => { Assert(DisposableSqlTarget.Reject("Server=localhost;Database=master;AttachDbFilename=x.mdf;Integrated Security=true") is not null, "accepted"); return Task.CompletedTask; });
await Check("Accept master target", () => { Assert(DisposableSqlTarget.Reject("Server=localhost;Database=master;User ID=x;Password=y") is null, "rejected"); return Task.CompletedTask; });

var server = Environment.GetEnvironmentVariable(Variable);
if (string.IsNullOrWhiteSpace(server))
{
    Console.WriteLine($"SKIP live SQL checks: {Variable} is not configured.");
    Console.WriteLine($"Passed: {passed}; Failed: {failed}");
    return failed == 0 ? 0 : 1;
}

await Check("Phase9: populated migration-five upgrade preserves records and repeat migration is a no-op", async () =>
{
    await using var upgrade = await DisposableSqlTarget.CreateAsync(server);
    await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(upgrade.ConnectionString).Options);
    var migrator = db.GetService<IMigrator>();
    await migrator.MigrateAsync("20261123100000_UsePhilippineLocalBillPaymentDates");
    var user = new ApplicationUser { UserName = "upgrade@example.test", NormalizedUserName = "UPGRADE@EXAMPLE.TEST",
        Email = "upgrade@example.test", NormalizedEmail = "UPGRADE@EXAMPLE.TEST", FullName = "Synthetic upgrade", BaseCurrency = "PHP" };
    db.Users.Add(user); await db.SaveChangesAsync();
    var category = new PersonalFinance.Domain.Entities.Category { UserId = user.Id, Name = "Upgrade", Type = PersonalFinance.Domain.Enums.TransactionType.Expense, IsActive = true };
    // The current entity includes IconKey, absent before migration seven. Seed the old schema explicitly.
    var categoryIds = await db.Database.SqlQuery<int>($"INSERT INTO Categories (UserId,Name,Type,ColorHEX,IsActive) OUTPUT INSERTED.CategoryId AS Value VALUES ({user.Id},N'Upgrade',N'Expense',NULL,1)").ToListAsync();
    category.CategoryId = categoryIds.Single();
    var row = new PersonalFinance.Domain.Entities.Transaction { UserId = user.Id, CategoryId = category.CategoryId,
        ClientId = Guid.NewGuid(), Type = PersonalFinance.Domain.Enums.TransactionType.Expense, Amount = 12.34m,
        CurrencyCode = "PHP", FxRate = 1, AmountBase = 12.34m, FxRateDate = new(2026, 11, 3), TransactionDate = new(2026, 11, 3) };
    db.Transactions.Add(row); await db.SaveChangesAsync();
    var id = row.TransactionId; var client = row.ClientId;
    await migrator.MigrateAsync(); await migrator.MigrateAsync(); db.ChangeTracker.Clear();
    var retained = await db.Transactions.SingleAsync();
    Assert(retained.TransactionId == id && retained.ClientId == client && retained.AmountBase == 12.34m
        && await db.Users.CountAsync() == 1 && await db.DeletedTransactions.CountAsync() == 0, "upgrade changed existing records");
    Assert((await db.Database.GetAppliedMigrationsAsync()).Count() == 7, "seventh migration missing");
});

await Check("Category customization: populated six-to-seven upgrade, strict icon guard and no-op preserve data", async () =>
{
    await using var upgrade = await DisposableSqlTarget.CreateAsync(server);
    await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(upgrade.ConnectionString).Options);
    var migrator = db.GetService<IMigrator>();
    await migrator.MigrateAsync("20261128102603_RetainDeletedTransactionIdentities");
    await db.Database.ExecuteSqlRawAsync("INSERT INTO Categories (UserId,Name,Type,ColorHEX,IsActive) VALUES (NULL,N'Preserved category',N'Expense','#123ABC',1)");
    await migrator.MigrateAsync();
    var row = await db.Categories.SingleAsync();
    Assert(row.Name == "Preserved category" && row.ColorHEX == "#123ABC" && row.IconKey is null && row.IsActive, "migration changed existing category data");
    var id = row.CategoryId;
    row.IconKey = "pill"; await db.SaveChangesAsync();
    foreach (var invalid in new[] { "Pill", "pill ", "unknown", "~auto " })
    {
        var rejected = false;
        try { await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Categories SET IconKey={invalid} WHERE CategoryId={id}"); }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 547) { rejected = true; }
        Assert(rejected, "SQL accepted unsupported icon");
    }
    await migrator.MigrateAsync(); db.ChangeTracker.Clear(); row = await db.Categories.SingleAsync();
    Assert(row.CategoryId == id && row.IconKey == "pill" && row.ColorHEX == "#123ABC" && (await db.Database.GetAppliedMigrationsAsync()).Count() == 7, "repeat migration changed saved values");
});

await using (var target = await DisposableSqlTarget.CreateAsync(server))
{
    Console.WriteLine("Disposable catalog created (" + DisposableSqlTarget.Prefix + "<run>).");
    var currentUser = new TestUser();
    var services = new ServiceCollection();
    var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:DefaultConnection"] = target.ConnectionString,
        ["Hangfire:Enabled"] = "false"
    }).Build();
    services.AddLogging();
    services.AddInfrastructure(configuration);
    services.AddDataProtection();
    var notificationFailure = new FailNotificationSave();
    services.ConfigureDbContext<ApplicationDbContext>(options => options.AddInterceptors(notificationFailure));
    services.AddSingleton<ICurrentUser>(currentUser);
    services.RemoveAll<IFrankfurterClient>();
    services.AddSingleton<IFrankfurterClient>(new FixedFx());
    await using var provider = services.BuildServiceProvider();

    async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> body)
    { await using var scope = provider.CreateAsyncScope(); return await body(scope.ServiceProvider); }

    await Check("All migrations apply to an empty catalog", async () =>
    {
        await InScope(async sp => { await sp.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync(); return 0; });
        var pending = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Database.GetPendingMigrationsAsync());
        var applied = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Database.GetAppliedMigrationsAsync());
        Assert(!pending.Any() && applied.Count() == 7, "migrations incomplete");
    });

    int userA = 0, userB = 0;
    await Check("Synthetic members are created with Identity", async () =>
    {
        userA = await CreateUser(provider, "sql.a@example.test");
        userB = await CreateUser(provider, "sql.b@example.test");
        Assert(userA > 0 && userB > 0 && userA != userB, "users");
    });

    int expenseCategory = 0;
    await Check("Category create persists for its owner only", async () =>
    {
        currentUser.Id = userA;
        var created = await InScope(sp => sp.GetRequiredService<ICategoryService>().CreateAsync(
            new CategoryWriteRequest { Name = "Groceries", Type = "Expense" }, false, default));
        Assert(created.Succeeded, created.Error ?? "");
        expenseCategory = created.Value!.CategoryId;
        currentUser.Id = userB;
        var other = await InScope(sp => sp.GetRequiredService<ICategoryService>().GetAsync(expenseCategory, default));
        Assert(other.StatusCode == 404, "user B saw user A's category");
    });

    await Check("Concurrent legacy icon imports are fill-only, idempotent and respect explicit automatic/manual preferences", async () =>
    {
        currentUser.Id = userA;
        var created = await InScope(sp => sp.GetRequiredService<ICategoryService>().CreateAsync(
            new CategoryWriteRequest { Name = "Legacy customization", Type = "Expense", ColorHEX = "#123ABC" }, false, default));
        Assert(created.Succeeded, created.Error ?? "create failed");
        var id = created.Value!.CategoryId;
        Task<FinanceResult<CategoryResponse>> Import(string icon) => InScope(sp => sp.GetRequiredService<ICategoryService>().UpdateAsync(id,
            new CategoryWriteRequest { Name = "Stale name", Type = "Income", ColorHEX = "#FFFFFF", IsActive = false, IconKey = icon, ImportIconIfMissing = true }, false, default));
        var imports = await Task.WhenAll(Import("pill"), Import("star"));
        Assert(imports.All(result => result.Succeeded), "concurrent import failed");
        var row = await InScope(sp => sp.GetRequiredService<ICategoryService>().GetAsync(id, default));
        Assert(row.Value!.IconKey is "pill" or "star" && row.Value.Name == "Legacy customization" && row.Value.Type == "Expense" && row.Value.ColorHEX == "#123ABC" && row.Value.IsActive, "import changed unrelated fields");
        var winner = row.Value.IconKey;
        Assert((await Import("card")).Value!.IconKey == winner, "retry overwrote an existing preference");
        foreach (var preference in new string?[] { null, "leaf" })
        {
            var updated = await InScope(sp => sp.GetRequiredService<ICategoryService>().UpdateAsync(id,
                new CategoryWriteRequest { Name = "Legacy customization", Type = "Expense", ColorHEX = "#123ABC", IconKey = preference }, false, default));
            Assert(updated.Succeeded && (await Import("card")).Value!.IconKey == preference, "import overwrote explicit automatic/manual mode");
        }
    });

    await Check("Concurrent identical transaction creates store exactly one row", async () =>
    {
        currentUser.Id = userA;
        var request = Expense(expenseCategory, Guid.NewGuid(), 125.50m);
        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            InScope(sp => sp.GetRequiredService<ITransactionService>().CreateAsync(request, default))));
        Assert(results.All(r => r.Succeeded), string.Join(";", results.Select(r => r.Error)));
        Assert(results.Select(r => r.Value!.TransactionId).Distinct().Count() == 1, "different IDs returned");
        var rows = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Transactions.CountAsync(t => t.ClientId == request.ClientId));
        Assert(rows == 1, $"{rows} rows stored");
    });

    await Check("Phase9: stale delete and delayed replay retain exactly one SQL deletion identity", async () =>
    {
        currentUser.Id = userA;
        var request = Expense(expenseCategory, Guid.NewGuid(), 50m);
        var created = await InScope(sp => sp.GetRequiredService<ITransactionService>().CreateAsync(request, default));
        var id = created.Value!.TransactionId;
        var edited = await InScope(sp => sp.GetRequiredService<ITransactionService>().UpdateAsync(id,
            new UpdateTransactionRequest { Type = "Expense", CategoryId = expenseCategory, Amount = 60m,
                CurrencyCode = "PHP", TransactionDate = request.TransactionDate, Version = created.Value.Version }, default));
        Assert(edited.Succeeded, "edit");
        var stale = await InScope(sp => sp.GetRequiredService<ITransactionService>().DeleteAsync(id, created.Value.Version, default));
        Assert(stale.StatusCode == 409, "stale client removed updated row");
        var removed = await InScope(sp => sp.GetRequiredService<ITransactionService>().DeleteAsync(id, edited.Value!.Version, default));
        Assert(removed.Succeeded, "delete");
        var retries = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => InScope(sp => sp.GetRequiredService<ITransactionService>().CreateAsync(request, default))));
        Assert(retries.All(r => r.StatusCode == 409), "delayed create was accepted");
        await InScope(async sp =>
        {
            var db = sp.GetRequiredService<ApplicationDbContext>();
            Assert(!await db.Transactions.AnyAsync(t => t.UserId == userA && t.ClientId == request.ClientId), "resurrected row");
            Assert(await db.DeletedTransactions.CountAsync(t => t.UserId == userA && t.ClientId == request.ClientId) == 1, "identity not retained");
            db.DeletedTransactions.Add(new PersonalFinance.Domain.Entities.DeletedTransaction
                { UserId = userA, ClientId = request.ClientId!.Value, TransactionId = id, DeletedAtUtc = DateTime.UtcNow });
            try { await db.SaveChangesAsync(); throw new Exception("duplicate identity accepted"); }
            catch (DbUpdateException) { }
            return 0;
        });
    });

    await Check("Phase9: failed delete rolls back the financial row and retained identity together", async () =>
    {
        currentUser.Id = userA;
        var request = Expense(expenseCategory, Guid.NewGuid(), 77m);
        var created = await InScope(sp => sp.GetRequiredService<ITransactionService>().CreateAsync(request, default));
        notificationFailure.DeleteArmed = true;
        try
        {
            await InScope(sp => sp.GetRequiredService<ITransactionService>().DeleteAsync(created.Value!.TransactionId, created.Value.Version, default));
            throw new Exception("delete failure not injected");
        }
        catch (IOException) { }
        await InScope(async sp =>
        {
            var db = sp.GetRequiredService<ApplicationDbContext>();
            Assert(await db.Transactions.AnyAsync(t => t.UserId == userA && t.ClientId == request.ClientId)
                && !await db.DeletedTransactions.AnyAsync(t => t.UserId == userA && t.ClientId == request.ClientId), "partial deletion");
            return 0;
        });
    });

    await Check("Monetary precision and historical FX snapshot persist", async () =>
    {
        currentUser.Id = userA;
        var tooPrecise = await InScope(sp => sp.GetRequiredService<ITransactionService>().CreateAsync(
            new CreateTransactionRequest { ClientId = Guid.NewGuid(), Type = "Expense", CategoryId = expenseCategory, Amount = 10.005m, CurrencyCode = "USD", TransactionDate = new DateOnly(2026, 11, 2) }, default));
        Assert(tooPrecise.StatusCode == 400, "three-decimal amount accepted");
        var created = await InScope(sp => sp.GetRequiredService<ITransactionService>().CreateAsync(
            new CreateTransactionRequest { ClientId = Guid.NewGuid(), Type = "Expense", CategoryId = expenseCategory, Amount = 10.01m, CurrencyCode = "USD", TransactionDate = new DateOnly(2026, 11, 2) }, default));
        Assert(created.Succeeded, created.Error ?? "");
        var stored = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Transactions.AsNoTracking().SingleAsync(t => t.TransactionId == created.Value!.TransactionId));
        Assert(stored.Amount == 10.01m && stored.FxRate == FixedFx.Rate, $"amount {stored.Amount}, rate {stored.FxRate}");
        Assert(stored.AmountBase == Math.Round(stored.Amount * FixedFx.Rate, 2, MidpointRounding.AwayFromZero), $"base {stored.AmountBase}");
    });

    await Check("Concurrent duplicate contribution ClientId records one ledger entry", async () =>
    {
        currentUser.Id = userA;
        var goal = await InScope(sp => sp.GetRequiredService<ISavingsGoalService>().CreateAsync(
            new CreateSavingsGoalRequest { Name = "Emergency fund", TargetAmount = 1000m }, default));
        Assert(goal.Succeeded, goal.Error ?? "");
        var request = new CreateGoalContributionRequest { ClientId = Guid.NewGuid(), Amount = 50m, ContributedOn = new DateOnly(2026, 11, 3) };
        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            InScope(sp => sp.GetRequiredService<ISavingsGoalService>().CreateContributionAsync(goal.Value!.GoalId, request, default))));
        Assert(results.All(r => r.Succeeded), string.Join(";", results.Select(r => r.Error)));
        var rows = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().GoalContributions.CountAsync(c => c.GoalId == goal.Value!.GoalId));
        Assert(rows == 1, $"{rows} contributions stored");
    });

    await Check("Concurrent bill payments for one occurrence record one receipt", async () =>
    {
        currentUser.Id = userA;
        var bill = await InScope(sp => sp.GetRequiredService<IRecurringBillService>().CreateAsync(
            new CreateRecurringBillRequest { Name = "Internet", CategoryId = expenseCategory, Amount = 1500m, CurrencyCode = "PHP", Frequency = "Monthly", FirstDueDate = new DateOnly(2026, 11, 20), ReminderDaysBefore = 3 }, default));
        Assert(bill.Succeeded, bill.Error ?? "");
        var results = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ =>
            InScope(sp => sp.GetRequiredService<IBillPaymentService>().PayAsync(bill.Value!.BillId,
                new PayBillRequest { ClientId = Guid.NewGuid(), DueDate = new DateOnly(2026, 11, 20) }, default))));
        Assert(results.Count(r => r.Succeeded) >= 1, "no payment succeeded");
        var receipts = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Transactions.CountAsync(t => t.BillId == bill.Value!.BillId));
        Assert(receipts == 1, $"{receipts} payment transactions stored");
    });

    await Check("C1 on SQL Server: two concurrent edits from the same version -> exactly one wins, the other 409, no lost update", async () =>
    {
        currentUser.Id = userA;
        var created = await InScope(sp => sp.GetRequiredService<ITransactionService>().CreateAsync(Expense(expenseCategory, Guid.NewGuid(), 100m), default));
        Assert(created.Succeeded, created.Error ?? "");
        var id = created.Value!.TransactionId; var seen = created.Value.Version;
        UpdateTransactionRequest Edit(decimal amount) => new() { Type = "Expense", CategoryId = expenseCategory, Amount = amount, CurrencyCode = "PHP", TransactionDate = new DateOnly(2026, 11, 3), Version = seen };
        for (var round = 0; round < 5; round++)
        {
            var results = await Task.WhenAll(new[] { 111m + round, 222m + round }.Select(a =>
                InScope(sp => sp.GetRequiredService<ITransactionService>().UpdateAsync(id, Edit(a), default))));
            Assert(results.Count(r => r.Succeeded) == 1 && results.Count(r => r.StatusCode == 409) == 1,
                "statuses " + string.Join(",", results.Select(r => r.StatusCode)));
            var winner = results.Single(r => r.Succeeded).Value!;
            var stored = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Transactions.AsNoTracking().SingleAsync(t => t.TransactionId == id));
            Assert(stored.Amount == winner.Amount, $"stored {stored.Amount} != winner {winner.Amount}");
            seen = winner.Version;
        }
    });

    await Check("Concurrent edit vs delete: one outcome only, never a half-applied row", async () =>
    {
        currentUser.Id = userA;
        var created = await InScope(sp => sp.GetRequiredService<ITransactionService>().CreateAsync(Expense(expenseCategory, Guid.NewGuid(), 50m), default));
        var id = created.Value!.TransactionId;
        var edit = new UpdateTransactionRequest { Type = "Expense", CategoryId = expenseCategory, Amount = 60m, CurrencyCode = "PHP", TransactionDate = new DateOnly(2026, 11, 3), Version = created.Value.Version };
        var update = InScope(sp => sp.GetRequiredService<ITransactionService>().UpdateAsync(id, edit, default));
        var delete = InScope(sp => sp.GetRequiredService<ITransactionService>().DeleteAsync(id, created.Value.Version, default));
        await Task.WhenAll(update, delete);
        var rows = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Transactions.AsNoTracking().Where(t => t.TransactionId == id).Select(t => t.Amount).ToListAsync());
        Assert(delete.Result.Succeeded || update.Result.Succeeded, "neither operation succeeded");
        if (delete.Result.Succeeded) Assert(rows.Count == 0 && (update.Result.Succeeded || update.Result.StatusCode is 404 or 409), "deleted but row remains or update misreported");
        else Assert(rows.Single() == 60m && delete.Result.StatusCode is 409 or 404, "update won but state inconsistent");
    });

    await Check("Rollback: a failed write inside the financial lock leaves no partial change", async () =>
    {
        currentUser.Id = userA;
        var before = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Transactions.CountAsync());
        // Category of the wrong type is rejected inside the locked write; nothing may be stored.
        var income = await InScope(sp => sp.GetRequiredService<ICategoryService>().CreateAsync(new CategoryWriteRequest { Name = "Salary", Type = "Income" }, false, default));
        var bad = await InScope(sp => sp.GetRequiredService<ITransactionService>().CreateAsync(Expense(income.Value!.CategoryId, Guid.NewGuid(), 10m), default));
        Assert(!bad.Succeeded && bad.StatusCode is 400 or 409, "mismatched category accepted: " + bad.StatusCode);
        var after = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Transactions.CountAsync());
        Assert(after == before, $"rows {before} -> {after}");
    });

    await Check("Notification save failure rolls back contribution and goal status on SQL Server", async () =>
    {
        currentUser.Id = userA;
        var goal = await InScope(sp => sp.GetRequiredService<ISavingsGoalService>().CreateAsync(
            new CreateSavingsGoalRequest { Name = "Rollback goal", TargetAmount = 100m }, default));
        notificationFailure.Armed = true;
        try
        {
            await InScope(sp => sp.GetRequiredService<ISavingsGoalService>().CreateContributionAsync(goal.Value!.GoalId,
                new CreateGoalContributionRequest { ClientId = Guid.NewGuid(), Amount = 100m, ContributedOn = new DateOnly(2026, 11, 3) }, default));
            throw new Exception("injected failure was not reached");
        }
        catch (IOException) { }
        await InScope(async sp =>
        {
            var db = sp.GetRequiredService<ApplicationDbContext>(); var id = goal.Value!.GoalId;
            Assert(!await db.GoalContributions.AnyAsync(c => c.GoalId == id) && !await db.GoalContributionRequests.AnyAsync(c => c.GoalId == id), "partial contribution/receipt");
            Assert(!await db.Notifications.AnyAsync(n => n.ReferenceType == "SavingsGoal" && n.ReferenceId == id), "false success notice");
            Assert((await db.SavingsGoals.SingleAsync(g => g.GoalId == id)).Status == PersonalFinance.Domain.Enums.SavingsGoalStatus.Active, "partial goal status");
            return 0;
        });
    });

    await Check("Notification save failure rolls back recorded payment and occurrence advance on SQL Server", async () =>
    {
        currentUser.Id = userA;
        var bill = await InScope(sp => sp.GetRequiredService<IRecurringBillService>().CreateAsync(
            new CreateRecurringBillRequest { Name = "Rollback bill", CategoryId = expenseCategory, Amount = 100m, CurrencyCode = "PHP", Frequency = "Monthly", FirstDueDate = new DateOnly(2026, 11, 20), ReminderDaysBefore = 3 }, default));
        notificationFailure.Armed = true;
        try
        {
            await InScope(sp => sp.GetRequiredService<IBillPaymentService>().PayAsync(bill.Value!.BillId,
                new PayBillRequest { ClientId = Guid.NewGuid(), DueDate = new DateOnly(2026, 11, 20) }, default));
            throw new Exception("injected failure was not reached");
        }
        catch (IOException) { }
        await InScope(async sp =>
        {
            var db = sp.GetRequiredService<ApplicationDbContext>(); var id = bill.Value!.BillId;
            Assert(!await db.Transactions.AnyAsync(t => t.BillId == id) && !await db.BillPaymentReceipts.AnyAsync(r => r.BillId == id), "partial payment/receipt");
            Assert(!await db.Notifications.AnyAsync(n => n.ReferenceType == "RecurringBill" && n.ReferenceId == id), "false success notice");
            Assert((await db.RecurringBills.SingleAsync(b => b.BillId == id)).NextDueDate == new DateOnly(2026, 11, 20), "partial occurrence advance");
            return 0;
        });
    });

    await Check("Notification save failure rolls back password and security stamp on SQL Server", async () =>
    {
        currentUser.Id = userA;
        var before = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Users.AsNoTracking().SingleAsync(u => u.Id == userA));
        notificationFailure.Armed = true;
        try
        {
            await InScope(sp => sp.GetRequiredService<IAccountService>().ChangePasswordAsync(userA,
                new PersonalFinance.Infrastructure.Authentication.Contracts.AccountChangePasswordRequest { CurrentPassword = "Synthetic!Pass123", NewPassword = "Changed!Pass456", ConfirmPassword = "Changed!Pass456" }, default));
            throw new Exception("injected failure was not reached");
        }
        catch (IOException) { }
        var after = await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Users.AsNoTracking().SingleAsync(u => u.Id == userA));
        Assert(before.PasswordHash == after.PasswordHash && before.SecurityStamp == after.SecurityStamp, "partial credential update");
        Assert(!await InScope(sp => sp.GetRequiredService<ApplicationDbContext>().Notifications.AnyAsync(n => n.UserId == userA && n.Type == "PasswordChanged")), "false security notice");
    });

    await Check("Ownership isolation: user B cannot read user A transactions", async () =>
    {
        currentUser.Id = userB;
        var page = await InScope(sp => sp.GetRequiredService<ITransactionService>().ListAsync(new TransactionQuery(), default));
        Assert(page.Succeeded && page.Value!.Items.Count == 0, "user B saw transactions");
    });
}
Console.WriteLine("Disposable catalog dropped.");
Console.WriteLine($"Passed: {passed}; Failed: {failed}");
return failed == 0 ? 0 : 1;

static CreateTransactionRequest Expense(int category, Guid clientId, decimal amount) => new()
{ ClientId = clientId, Type = "Expense", CategoryId = category, Amount = amount, CurrencyCode = "PHP", TransactionDate = new DateOnly(2026, 11, 3) };

static async Task<int> CreateUser(IServiceProvider provider, string email)
{
    await using var scope = provider.CreateAsyncScope();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var user = new ApplicationUser { Email = email, UserName = email, FullName = "SQL Test", LockoutEnabled = true };
    var result = await users.CreateAsync(user, "Synthetic!Pass123");
    if (!result.Succeeded) throw new Exception(string.Join(",", result.Errors.Select(e => e.Code)));
    return user.Id;
}

internal sealed class TestUser : ICurrentUser
{
    public int Id;
    public int? UserId => Id == 0 ? null : Id;
    public bool Owns(int resourceOwnerId) => Id != 0 && Id == resourceOwnerId;
    public bool IsAdministrator => false;
}

internal sealed class FixedFx : IFrankfurterClient
{
    public const decimal Rate = 58.12345678m;
    public Task<bool> SupportsAsync(string code, CancellationToken ct) => Task.FromResult(code is "USD" or "PHP" or "EUR");
    public Task<FxQuote> GetRateAsync(string source, string target, DateOnly date, CancellationToken ct) =>
        Task.FromResult(new FxQuote(source, target, date, Rate));
}

internal sealed class FailNotificationSave : Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesInterceptor
{
    public bool Armed, DeleteArmed;
    public override ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> SavingChangesAsync(
        Microsoft.EntityFrameworkCore.Diagnostics.DbContextEventData eventData, Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (Armed && eventData.Context!.ChangeTracker.Entries<PersonalFinance.Domain.Entities.Notification>().Any(e => e.State == EntityState.Added))
        { Armed = false; throw new IOException("Injected notification persistence failure"); }
        return ValueTask.FromResult(result);
    }

    public override ValueTask<int> SavedChangesAsync(Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesCompletedEventData eventData,
        int result, CancellationToken cancellationToken = default)
    {
        // Fail after SQL has inserted the identity and removed the row, before the write scope commits.
        if (DeleteArmed && eventData.Context!.ChangeTracker.Entries<PersonalFinance.Domain.Entities.DeletedTransaction>().Any())
        { DeleteArmed = false; throw new IOException("Injected post-SQL deletion failure"); }
        return ValueTask.FromResult(result);
    }
}
