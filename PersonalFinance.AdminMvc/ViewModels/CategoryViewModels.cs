using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PersonalFinance.AdminMvc.Services.Contracts;

namespace PersonalFinance.AdminMvc.ViewModels;

public sealed class CategoryIndexViewModel
{
    [RegularExpression("^(Income|Expense)$")] public string? Type { get; set; }
    [Range(1, int.MaxValue)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 50;
    [StringLength(50)] public string? Search { get; set; }
    [RegularExpression("^(active|inactive)$")] public string? State { get; set; }
    [RegularExpression("^(name|name-desc|type|state)$")] public string? Sort { get; set; }
    public IReadOnlyList<CategoryResponse> Categories { get; set; } = [];
    public bool HasPrevious => Page > 1;
    public bool HasNext { get; set; }
    public string? Error { get; set; }
}

public sealed class CategoryCreateViewModel : CategoryCustomizationInput
{
    [Required(ErrorMessage = "Enter a category name."), StringLength(50, ErrorMessage = "Category names can be up to 50 characters."), SingleLineText(ErrorMessage = "Category names can't contain line breaks or control characters.")] public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "Choose Income or Expense."), RegularExpression("^(Income|Expense)$", ErrorMessage = "Choose Income or Expense.")] public string Type { get; set; } = "Expense";
    [Display(Name = "Color (optional)"), RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Choose a color from the palette.")]
    public string? ColorHEX { get; set; }
    [Display(Name = "Active")] public bool IsActive { get; set; } = true;
}

public sealed class CategoryEditViewModel : CategoryCustomizationInput
{
    [Required(ErrorMessage = "Enter a category name."), StringLength(50, ErrorMessage = "Category names can be up to 50 characters."), SingleLineText(ErrorMessage = "Category names can't contain line breaks or control characters.")] public string Name { get; set; } = string.Empty;
    [Display(Name = "Color (optional)"), RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Choose a color from the palette.")]
    public string? ColorHEX { get; set; }
    [Display(Name = "Active")] public bool IsActive { get; set; }
    public bool ConfirmDeactivation { get; set; }
    // Protected nonsecret category snapshot, bound to this MVC session. Not an API token.
    [Required, StringLength(8192)] public string OriginalState { get; set; } = string.Empty;
    [BindNever] public string CurrentType { get; set; } = string.Empty;
    [BindNever] public bool CurrentIsActive { get; set; }
}
