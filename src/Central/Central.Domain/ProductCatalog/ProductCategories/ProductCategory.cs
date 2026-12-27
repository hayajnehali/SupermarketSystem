using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog.ProductCategories;

/// <summary>
/// يمثّل Aggregate تصنيف المنتجات؛ يحتفظ بالتصنيف الأب والرمز والاسم والوصف متعدد اللغات، ويفرض قواعد صحة بيانات التصنيف وحالة تفعيله.
/// </summary>
public sealed class ProductCategory : AggregateRoot
{
    private ProductCategory() { }

    public Guid? ParentCategoryId { get; private set; }
    public string CategoryCode { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public LocalizedString? Description { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static ProductCategory Create(
        Guid? parentCategoryId,
        string categoryCode,
        LocalizedString name,
        LocalizedString? description,
        int displayOrder)
    {
        if (parentCategoryId == Guid.Empty)
            throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "Parent category ID is invalid.", nameof(parentCategoryId));
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryCode);
        ArgumentNullException.ThrowIfNull(name);

        if (!string.Equals(categoryCode, categoryCode.Trim(), StringComparison.Ordinal))
            throw new InvalidInputException(ValidationMessageKeys.SurroundingWhitespace, "Category code cannot contain leading or trailing whitespace.", nameof(categoryCode));

        ValidateLocalizedLength(name, 150, nameof(name));
        ValidateOptionalLocalizedLength(description, 500, nameof(description));

        if (categoryCode.Length > 50)
            throw new InvalidInputException(ValidationMessageKeys.TooLong, "Category code cannot exceed 50 characters.", nameof(categoryCode), 50);
        if (displayOrder < 0)
            throw new InvalidInputException(ValidationMessageKeys.AtLeast, "Display order cannot be negative.", nameof(displayOrder), 0);

        return new ProductCategory
        {
            ParentCategoryId = parentCategoryId,
            CategoryCode = categoryCode,
            Name = name,
            Description = description,
            DisplayOrder = displayOrder
        };
    }

    public void UpdateDetails(LocalizedString name, LocalizedString? description, int displayOrder)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(name);
        ValidateLocalizedLength(name, 150, nameof(name));
        ValidateOptionalLocalizedLength(description, 500, nameof(description));
        if (displayOrder < 0)
            throw new InvalidInputException(ValidationMessageKeys.AtLeast, "Display order cannot be negative.", nameof(displayOrder), 0);

        Name = name;
        Description = description;
        DisplayOrder = displayOrder;
    }

    public void Deactivate()
    {
        EnsureActive();
        IsActive = false;
    }

    private static void ValidateLocalizedLength(LocalizedString value, int maxLength, string parameterName)
    {
        if (value.Arabic.Length > maxLength || value.English.Length > maxLength)
            throw new InvalidInputException(ValidationMessageKeys.TextTooLong, $"Each language value cannot exceed {maxLength} characters.", parameterName, maxLength);
    }

    private static void ValidateOptionalLocalizedLength(LocalizedString? value, int maxLength, string parameterName)
    {
        if (value is not null)
            ValidateLocalizedLength(value, maxLength, parameterName);
    }

    private void EnsureActive()
    {
        if (!IsActive)
            throw new RuleViolationException("ProductCategory.Inactive", "An inactive category cannot be modified.");
    }
}