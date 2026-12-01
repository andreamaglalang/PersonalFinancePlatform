using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PersonalFinance.AdminMvc.Authentication;
using PersonalFinance.AdminMvc.Controllers;
using PersonalFinance.AdminMvc.Services;
using PersonalFinance.AdminMvc.Services.Contracts;

internal static class InlineCategoryChecks
{
    public static async Task RunAsync()
    {
        var count = 0;
        void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); count++; }
        var type = typeof(InlineCategoriesController);
        Check(type.GetCustomAttributes(typeof(AuthorizeAttribute), true).Length == 1, "Gateway needs authentication.");
        Check(type.GetMethod("Save")!.IsDefined(typeof(ValidateAntiForgeryTokenAttribute), true), "Inline writes need antiforgery.");
        using var sessions = new AdminSessionStore();
        var user = new CurrentUserResponse(7, "Fixture", "fixture@example.test", "PHP", ["User"]);
        var session = sessions.Create(new AuthenticationResponse { User = user, AccessToken = "fixture",
            RefreshToken = "fixture", AccessTokenExpiresAtUtc = DateTime.UtcNow.AddHours(1), RefreshTokenExpiresAtUtc = DateTime.UtcNow.AddDays(1) }, user)!;
        var claims = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "7"), new Claim(AdminSessionStore.SessionClaim, session.Id)], "fixture");
        var api = new Categories();
        var controller = new InlineCategoriesController(api, sessions) {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(claims) } } };
        InlineCategoryInput Input(int id = 0) => new() { Id = id, Name = " Travel ", Type = "Expense", ColorHEX = "#7C3AED",
            OriginalName = "Food", OriginalColor = null };
        var created = (JsonResult)await controller.Save(Input(), default);
        Check(created.Value is CategoryResponse { CategoryId: 900, Name: "Travel" }, "Create returns the confirmed category identity for selection.");
        Check(api.Last is { IsActive: true, Name: "Travel", Type: "Expense" } && api.Route == "member-create", "Creation uses existing member rules and trimmed name.");
        var edited = (JsonResult)await controller.Save(Input(3), default);
        Check(edited.Value is CategoryResponse { CategoryId: 3 } && api.Last!.IsActive == false, "Edit preserves ID and activation state.");
        Check(api.Route == "member-update", "Edit cannot use the administrator endpoint.");
        api.Default = true;
        var calls = api.Writes;
        Check(await controller.Save(Input(3), default) is ForbidResult && api.Writes == calls, "Shared categories cannot be edited by members.");
        api.Default = false;
        var stale = Input(3); stale.OriginalName = "Outdated";
        Check(await controller.Save(stale, default) is ConflictResult && api.Writes == calls, "An intervening rename prevents an unreviewed overwrite.");
        var wrongType = Input(3); wrongType.Type = "Income";
        Check(await controller.Save(wrongType, default) is ConflictResult && api.Writes == calls, "Inline edit cannot change category type.");
        var admin = Input(); admin.Admin = true;
        Check(await controller.Save(admin, default) is ForbidResult && api.Writes == calls, "Member cannot request administrator creation.");
        Check(await controller.Options(true, default) is ForbidResult, "Member cannot enumerate administrator context.");
        api.Failure = CategoryFailure.Forbidden;
        Check(await controller.Save(Input(99), default) is StatusCodeResult { StatusCode: 403 } && api.Writes == calls, "Upstream ownership denial does not send a write.");
        api.Failure = CategoryFailure.Unavailable;
        Check(await controller.Save(Input(), default) is StatusCodeResult { StatusCode: 503 }, "Unknown create outcome is reported without automatic retry.");
        api.Failure = CategoryFailure.None;
        var options = (JsonResult)await controller.Options(false, default);
        Check(api.Pages.SequenceEqual(new[] { 1, 2 }) && ((System.Collections.IEnumerable)options.Value!).Cast<object>().Count() == 101,
            "Options refresh every page rather than dropping later categories.");
        foreach (var name in new[] { "", new string('X', 51) }) {
            var input = Input(); input.Name = name;
            Check(!Validator.TryValidateObject(input, new ValidationContext(input), [], true), "Invalid names rejected by MVC model validation.");
        }
        var invalid = Input(); invalid.Name = "Bad\nName";
        Check(await controller.Save(invalid, default) is BadRequestResult, "Control characters cannot bypass inline validation.");
        claims.AddClaim(new Claim(ClaimTypes.Role, OwliRoles.Administrator));
        api.Default = true;
        Check(await controller.Save(admin, default) is JsonResult && api.Route == "admin-create", "Authorized admin uses existing default creation endpoint.");
        claims.RemoveClaim(claims.FindFirst(ClaimTypes.Role)!);
        claims.RemoveClaim(claims.FindFirst(ClaimTypes.NameIdentifier)!);
        claims.AddClaim(new Claim(ClaimTypes.NameIdentifier, "8"));
        calls = api.Writes;
        Check(await controller.Save(Input(), default) is StatusCodeResult { StatusCode: 401 } && api.Writes == calls,
            "A session belonging to another account cannot write categories.");
        Console.WriteLine($"Inline MVC category checks: {count} passed, 0 failed (fake API; no database writes).");
    }

    private sealed class Categories : ICategoryApiClient
    {
        public bool Default;
        public int Writes;
        public string? Route;
        public CategoryWriteRequest? Last;
        public CategoryFailure Failure;
        public List<int> Pages = [];
        private CategoryResponse Row(int id) => new() { CategoryId = id, Name = "Food", Type = "Expense", ColorHEX = null, IsActive = false, IsSystemDefault = Default };
        public Task<CategoryResult<CategoryResponse>> GetAsync(int id, string t, CancellationToken ct) => Task.FromResult(Failure == CategoryFailure.None
            ? CategoryResult<CategoryResponse>.Success(Row(id)) : CategoryResult<CategoryResponse>.Fail(Failure));
        public Task<CategoryResult<CategoryPageResponse>> ListAsync(string? type, int page, int size, string t, CancellationToken ct) {
            Pages.Add(page); return Task.FromResult(CategoryResult<CategoryPageResponse>.Success(new() { Page = page, PageSize = size,
                TotalCount = 101, Items = Enumerable.Range(page == 1 ? 1 : 101, page == 1 ? 100 : 1).Select(Row).ToArray() })); }
        private Task<CategoryResult<CategoryResponse>> Write(int id, CategoryWriteRequest r, string route) {
            Writes++; Last = r; Route = route;
            return Task.FromResult(Failure == CategoryFailure.None ? CategoryResult<CategoryResponse>.Success(new() { CategoryId = id,
                Name = r.Name, Type = r.Type, ColorHEX = r.ColorHEX, IsActive = r.IsActive ?? true, IsSystemDefault = Default }) : CategoryResult<CategoryResponse>.Fail(Failure)); }
        public Task<CategoryResult<CategoryResponse>> CreateMemberAsync(CategoryWriteRequest r, string t, CancellationToken c) => Write(900, r, "member-create");
        public Task<CategoryResult<CategoryResponse>> UpdateMemberAsync(int id, CategoryWriteRequest r, string t, CancellationToken c) => Write(id, r, "member-update");
        public Task<CategoryResult<CategoryResponse>> CreateAsync(CategoryWriteRequest r, string t, CancellationToken c) => Write(900, r, "admin-create");
        public Task<CategoryResult<CategoryResponse>> UpdateAsync(int id, CategoryWriteRequest r, string t, CancellationToken c) => Write(id, r, "admin-update");
        public Task<CategoryResult<bool>> DeleteMemberAsync(int id, string t, CancellationToken c) => throw new NotSupportedException();
    }
}
