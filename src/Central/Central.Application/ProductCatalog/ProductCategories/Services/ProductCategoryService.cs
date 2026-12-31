using Central.Application.Abstractions;
using Central.Application.ProductCatalog.ProductCategories.Errors;
using Central.Application.ProductCatalog.ProductCategories.Repositories;
using Central.Application.ProductCatalog.ProductCategories.Requests;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.ProductCatalog.ProductCategories;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.ProductCategories.Services;

/// <summary>
/// ينسّق حالات استخدام تصنيفات المنتجات؛ يتحقق من الرمز والتصنيف الأب، وينشئ Aggregate ثم يحفظ مرة واحدة عند حدود حالة الاستخدام.
/// </summary>
public sealed class ProductCategoryService(
    IProductCategoryRepository categories,
    ICentralUnitOfWork unitOfWork,
    RequestValidator validator)
{
    public async Task<Result<Guid>> CreateAsync(
        CreateProductCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);

        var categoryCode = request.CategoryCode;
        if (string.IsNullOrWhiteSpace(categoryCode))
            return Result<Guid>.Failure(Error.Validation(
                ValidationMessageKeys.Required, "Category code is required.", nameof(request.CategoryCode)));

        if (!string.Equals(categoryCode, categoryCode.Trim(), StringComparison.Ordinal))
        {
            return Result<Guid>.Failure(Error.Validation(
                ValidationMessageKeys.SurroundingWhitespace, "Category code cannot contain leading or trailing whitespace.", nameof(request.CategoryCode)));
        }

        var checks = await categories.CheckNewCategoryAsync(categoryCode, request.ParentCategoryId, cancellationToken);
        if (checks.CodeExists)
            return Result<Guid>.Failure(ProductCategoryErrors.CodeInUse(categoryCode));

        if (request.ParentCategoryId is { } parentId && !checks.ParentIsAvailable)
            return Result<Guid>.Failure(ProductCategoryErrors.ParentNotAvailable(parentId));


        var created = ApplicationResults.RunDomainAction(ProductCategoryErrors.RuleViolation, () => ProductCategory.Create(
            request.ParentCategoryId,
            categoryCode,
            request.Name,
            request.Description,
            request.DisplayOrder));
        if (!created.IsSuccess)
            return Result<Guid>.Failure(created.Errors);

        categories.Add(created.Data);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(created.Data.Id) : Result<Guid>.Failure(commit.Errors);
    }

    public async Task<Result> UpdateAsync(
        Guid categoryId, UpdateProductCategoryRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await LoadChangeAndSaveAsync(
                categoryId,
                category => category.UpdateDetails(request.Name, request.Description, request.DisplayOrder),
                cancellationToken)
            : validation;
    }

    public Task<Result> DeactivateAsync(Guid categoryId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(categoryId, category => category.Deactivate(), cancellationToken);

    private async Task<Result> LoadChangeAndSaveAsync(
        Guid categoryId, Action<ProductCategory> change, CancellationToken cancellationToken)
    {
        if (await categories.GetByIdAsync(categoryId, cancellationToken) is not { } category)
            return Result.Failure(ProductCategoryErrors.NotFound(categoryId));

        var changed = ApplicationResults.RunDomainAction(ProductCategoryErrors.RuleViolation, () => change(category));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }
}
