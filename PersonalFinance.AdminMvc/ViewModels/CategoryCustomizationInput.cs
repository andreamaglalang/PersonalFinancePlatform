using System.ComponentModel.DataAnnotations;
using PersonalFinance.AdminMvc.Services.Contracts;
using PersonalFinance.Domain.Categories;

namespace PersonalFinance.AdminMvc.ViewModels;

public class CategoryCustomizationInput : IValidatableObject
{
    [RegularExpression("^(Keep|Auto|Manual)$")] public string IconMode { get; set; } = "Keep";
    [StringLength(16)] public string? IconKey { get; set; }
    public virtual IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (IconMode == "Manual" && !CategoryCatalog.IsKnown(IconKey))
            yield return new("Choose an icon from the catalog.", [nameof(IconKey)]);
    }
    public CategoryWriteRequest Customize(CategoryWriteRequest request)
    {
        if (IconMode != "Keep") request.IconKey = IconMode == "Auto" ? null : IconKey;
        return request;
    }
}
