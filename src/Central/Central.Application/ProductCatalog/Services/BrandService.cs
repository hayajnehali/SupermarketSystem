using Central.Application.Abstractions;
using Central.Application.ProductCatalog.Interfaces;
using Central.Application.ProductCatalog.Requests;
using Central.Domain.ProductCatalog;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Services;

/// <summary>
/// ينسق حالات استخدام العلامات التجارية، مثل الإنشاء وتحديث الاسم والتعطيل، ويتعامل مع المستودع ويحفظ التغييرات عبر Unit of Work.
/// </summary>
public sealed class BrandService(IBrandRepository brands, ICentralUnitOfWork unitOfWork)
{
    public async Task<Guid> CreateAsync(CreateBrandRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var brand = Brand.Create(request.BrandCode, request.Name);
        if (await brands.ExistsByCodeAsync(brand.BrandCode, cancellationToken))
            throw new InvalidOperationException($"Brand code '{brand.BrandCode}' is already in use.");
        brands.Add(brand);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return brand.Id;
    }

    public async Task UpdateNameAsync(Guid brandId, LocalizedString name, CancellationToken cancellationToken = default)
    {
        var brand = await brands.GetByIdAsync(brandId, cancellationToken)
            ?? throw new InvalidOperationException($"Brand '{brandId}' does not exist.");
        brand.UpdateName(name);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(Guid brandId, CancellationToken cancellationToken = default)
    {
        var brand = await brands.GetByIdAsync(brandId, cancellationToken)
            ?? throw new InvalidOperationException($"Brand '{brandId}' does not exist.");
        brand.Deactivate();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}