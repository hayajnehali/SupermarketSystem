using Central.Application.Abstractions;
using Central.Application.ProductCatalog.Interfaces;
using Central.Application.ProductCatalog.Requests;
using Central.Domain.ProductCatalog;

namespace Central.Application.ProductCatalog.Services;

/// <summary>
/// ينسّق حالات استخدام تصنيفات المنتجات؛ يتحقق من الرمز والتصنيف الأب، وينشئ Aggregate ثم يحفظ مرة واحدة عند حدود حالة الاستخدام.
/// </summary>
public sealed class ProductCategoryService(
    IProductCategoryRepository categories,
    ICentralUnitOfWork unitOfWork)
{
    public async Task<Guid> CreateAsync(
        CreateProductCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var categoryCode = request.CategoryCode;
        if (string.IsNullOrWhiteSpace(categoryCode))
            throw new ArgumentException("Category code is required.", nameof(request));

        if (!string.Equals(categoryCode, categoryCode.Trim(), StringComparison.Ordinal))
            throw new ArgumentException(
                "Category code cannot contain leading or trailing whitespace.",
                nameof(request));

        if (await categories.ExistsByCodeAsync(categoryCode, cancellationToken))
            throw new InvalidOperationException($"Category code '{categoryCode}' is already in use.");

        if (request.ParentCategoryId is { } parentId
            && !await categories.IsActiveByIdAsync(parentId, cancellationToken))
        {
            throw new InvalidOperationException($"Parent category '{parentId}' does not exist or is inactive.");
        }

        var category = ProductCategory.Create(
            request.ParentCategoryId,
            categoryCode,
            request.Name,
            request.Description,
            request.DisplayOrder);

        categories.Add(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return category.Id;
    }
}
