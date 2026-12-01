namespace PersonalFinance.Domain.Categories;

/// <summary>NULL is a legacy unset value; explicit automatic mode must survive a competing device import.</summary>
public static class CategoryIconStorage
{
    public const string Automatic = "~auto";
    public static string? PublicKey(string? stored) => stored == Automatic ? null : stored;
    public static string? Store(string? key, bool specified) => specified ? key ?? Automatic : null;
}
