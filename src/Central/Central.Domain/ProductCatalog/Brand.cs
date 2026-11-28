using Central.Domain.Common;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog;

/// <summary>
/// يمثل Aggregate العلامة التجارية المملوك لـ Central، ويحافظ على رمز العلامة كما أدخله المستخدم ويدير حالة تفعيلها واسمها متعدد اللغات.
/// </summary>
public sealed class Brand : AggregateRoot
{
    private Brand() { }

    public string BrandCode { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;

    public static Brand Create(string brandCode, LocalizedString name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brandCode);
        ArgumentNullException.ThrowIfNull(name);
        if (!string.Equals(brandCode, brandCode.Trim(), StringComparison.Ordinal))
            throw new ArgumentException("Brand code cannot contain leading or trailing whitespace.", nameof(brandCode));
        if (brandCode.Length > 50)
            throw new ArgumentOutOfRangeException(nameof(brandCode), "Brand code cannot exceed 50 characters.");
        ValidateName(name);

        return new Brand { BrandCode = brandCode, Name = name };
    }

    public void UpdateName(LocalizedString name)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(name);
        ValidateName(name);
        Name = name;
    }

    public void Deactivate()
    {
        EnsureActive();
        IsActive = false;
    }

    private static void ValidateName(LocalizedString name)
    {
        if (name.Arabic.Length > 150 || name.English.Length > 150)
            throw new ArgumentOutOfRangeException(nameof(name), "Each brand name language value cannot exceed 150 characters.");
    }

    private void EnsureActive()
    {
        if (!IsActive)
            throw new InvalidOperationException("An inactive brand cannot be modified.");
    }
}