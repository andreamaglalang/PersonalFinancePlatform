namespace PersonalFinance.AdminMvc.ViewModels;

public sealed record InlineCategoryField(string SelectId, string Type = "Expense", bool Admin = false, int? FixedId = null);
