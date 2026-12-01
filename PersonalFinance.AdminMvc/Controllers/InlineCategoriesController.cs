using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinance.AdminMvc.Authentication;
using PersonalFinance.AdminMvc.Services;
using PersonalFinance.AdminMvc.Services.Contracts;

namespace PersonalFinance.AdminMvc.Controllers;

// Same-origin presentation gateway. Tokens stay server-side; all writes still use the existing API.
[Authorize(Policy = AuthorizationConfiguration.UserPolicy), RequestSizeLimit(4096)]
public sealed class InlineCategoriesController(ICategoryApiClient categories, AdminSessionStore sessions) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Icon(int id, CancellationToken ct)
    {
        var (status, token) = await MemberSessionGate.AcquireAsync(User, sessions, HttpContext, ct);
        if (status != 200) return StatusCode(status);
        var result = await categories.GetAsync(id, token!, ct);
        if (!result.Succeeded) return await Failure(result.Failure);
        return PartialView("~/Areas/Member/Views/Shared/_ActivityCategoryIcon.cshtml", ActivityProjection.IconKey(result.Value!.Name, result.Value.Type, result.Value.IconKey));
    }
    [HttpGet]
    public async Task<IActionResult> Options(bool admin, CancellationToken ct)
    {
        if (admin && !User.IsInRole(OwliRoles.Administrator)) return Forbid();
        var (status, token) = await MemberSessionGate.AcquireAsync(User, sessions, HttpContext, ct);
        if (status != 200) return StatusCode(status);
        var all = new List<CategoryResponse>();
        for (var page = 1; page <= 50; page++)
        {
            var result = await categories.ListAsync(null, page, 100, token!, ct);
            if (!result.Succeeded) return await Failure(result.Failure);
            all.AddRange(result.Value!.Items);
            if (all.Count >= result.Value.TotalCount)
                return Json(all.Select(c => new { c.CategoryId, c.Name, c.Type, c.ColorHEX, c.IconKey, c.IsActive,
                    editable = admin ? c.IsSystemDefault : !c.IsSystemDefault }));
            if (result.Value.Items.Count == 0) break;
        }
        return StatusCode(503);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([FromForm] InlineCategoryInput input, CancellationToken ct)
    {
        if (input.Admin && !User.IsInRole(OwliRoles.Administrator)) return Forbid();
        if (!ModelState.IsValid || input.Id < 0 || string.IsNullOrWhiteSpace(input.Name)
            || input.Name.Any(char.IsControl)) return BadRequest();
        var (status, token) = await MemberSessionGate.AcquireAsync(User, sessions, HttpContext, ct);
        if (status != 200) return StatusCode(status);
        var active = true;
        if (input.Id > 0)
        {
            var current = await categories.GetAsync(input.Id, token!, ct);
            if (!current.Succeeded) return await Failure(current.Failure);
            var c = current.Value!;
            if (input.Admin != c.IsSystemDefault) return Forbid();
            // Type and activation cannot be changed by an inline editor. Detect an intervening edit.
            if (input.Type != c.Type || input.OriginalName != c.Name || input.OriginalColor != c.ColorHEX || input.OriginalIcon != c.IconKey)
                return Conflict();
            active = c.IsActive;
        }
        var body = input.Customize(new CategoryWriteRequest { Name = input.Name.Trim(), Type = input.Type,
            ColorHEX = input.ColorHEX, IsActive = active });
        var result = input.Id == 0
            ? input.Admin ? await categories.CreateAsync(body, token!, ct) : await categories.CreateMemberAsync(body, token!, ct)
            : input.Admin ? await categories.UpdateAsync(input.Id, body, token!, ct) : await categories.UpdateMemberAsync(input.Id, body, token!, ct);
        return result.Succeeded ? Json(result.Value) : await Failure(result.Failure);
    }

    private async Task<IActionResult> Failure(CategoryFailure failure)
    {
        if (failure == CategoryFailure.Unauthorized)
            await MemberSessionGate.RejectAsync(User, sessions, HttpContext);
        return StatusCode(failure switch { CategoryFailure.BadRequest => 400, CategoryFailure.Unauthorized => 401,
            CategoryFailure.Forbidden => 403, CategoryFailure.NotFound => 404, CategoryFailure.Conflict => 409,
            CategoryFailure.RateLimited => 429, _ => 503 });
    }
}

public sealed class InlineCategoryInput : PersonalFinance.AdminMvc.ViewModels.CategoryCustomizationInput
{
    public int Id { get; set; }
    public bool Admin { get; set; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(50)]
    public string Name { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.RegularExpression("^(Income|Expense)$")]
    public string Type { get; set; } = "";
    [System.ComponentModel.DataAnnotations.RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string? ColorHEX { get; set; }
    public string? OriginalName { get; set; }
    public string? OriginalColor { get; set; }
    public string? OriginalIcon { get; set; }
}
