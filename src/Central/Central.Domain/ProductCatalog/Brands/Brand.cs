using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog.Brands;

/// <summary>
/// يمثّل Aggregate العلامة التجارية في النظام المركزي، ويحافظ على رمزها كما أدخله المستخدم ويدير اسمها متعدد اللغات وحالة تفعيلها.
/// </summary>
public sealed class Brand : AggregateRoot
{
    private Brand() { }

    public string BrandCode { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public LocalizedString? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Brand Create(string brandCode, LocalizedString name, LocalizedString? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brandCode);
        ArgumentNullException.ThrowIfNull(name);
        if (!string.Equals(brandCode, brandCode.Trim(), StringComparison.Ordinal))
            throw new InvalidInputException(ValidationMessageKeys.SurroundingWhitespace, "Brand code cannot contain leading or trailing whitespace.", nameof(brandCode));
        if (brandCode.Length > 50)
            throw new InvalidInputException(ValidationMessageKeys.TooLong, "Brand code cannot exceed 50 characters.", nameof(brandCode), 50);
        ValidateName(name);
        ValidateDescription(description);

        return new Brand { BrandCode = brandCode, Name = name, Description = description };
    }

    public void UpdateName(LocalizedString name)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(name);
        ValidateName(name);
        Name = name;
    }

    public void UpdateDescription(LocalizedString? description)
    {
        EnsureActive();
        ValidateDescription(description);
        Description = description;
    }

    public void Deactivate()
    {
        EnsureActive();
        IsActive = false;
    }

    private static void ValidateName(LocalizedString name)
    {
        if (name.Arabic.Length > 150 || name.English.Length > 150)
            throw new InvalidInputException(ValidationMessageKeys.TextTooLong, "Each brand name language value cannot exceed 150 characters.", nameof(name), 150);
    }

    private static void ValidateDescription(LocalizedString? description)
    {
        if (description is not null && (description.Arabic.Length > 500 || description.English.Length > 500))
            throw new InvalidInputException(ValidationMessageKeys.TextTooLong, "Each brand description language value cannot exceed 500 characters.", nameof(description), 500);
    }

    private void EnsureActive()
    {
        if (!IsActive)
            throw new RuleViolationException("Brand.Inactive", "An inactive brand cannot be modified.");
    }
}
