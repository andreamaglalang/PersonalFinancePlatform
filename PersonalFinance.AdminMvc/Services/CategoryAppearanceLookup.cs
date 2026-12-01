using PersonalFinance.AdminMvc.Authentication;
using PersonalFinance.AdminMvc.Services.Contracts;

namespace PersonalFinance.AdminMvc.Services;

/// <summary>Request-scoped metadata only. One bounded list read per page; never a cross-account cache.</summary>
public sealed class CategoryAppearanceLookup(ICategoryApiClient api, AdminSessionStore sessions)
{
    public static Task<CategoryResponse?> FindAsync(int id, HttpContext context) =>
        context.RequestServices.GetService<CategoryAppearanceLookup>()?.GetAsync(id, context)
            ?? Task.FromResult<CategoryResponse?>(null);
    private Task<IReadOnlyDictionary<int, CategoryResponse>>? pending;
    public async Task<CategoryResponse?> GetAsync(int id, HttpContext context) =>
        (await (pending ??= LoadAsync(context))).GetValueOrDefault(id);

    private async Task<IReadOnlyDictionary<int, CategoryResponse>> LoadAsync(HttpContext context)
    {
        var (status, token) = await MemberSessionGate.AcquireAsync(context.User, sessions, context, context.RequestAborted);
        if (status != 200) return new Dictionary<int, CategoryResponse>();
        var rows = new Dictionary<int, CategoryResponse>();
        for (var page = 1; page <= 50; page++)
        {
            var result = await api.ListAsync(null, page, 100, token!, context.RequestAborted);
            if (!result.Succeeded) return new Dictionary<int, CategoryResponse>();
            foreach (var item in result.Value!.Items) rows[item.CategoryId] = item;
            if (rows.Count >= result.Value.TotalCount) return rows;
            if (result.Value.Items.Count == 0) break;
        }
        return new Dictionary<int, CategoryResponse>();
    }
}
