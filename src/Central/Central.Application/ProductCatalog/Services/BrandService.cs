using Central.Application.Abstractions;
using Central.Application.ProductCatalog.Interfaces;
using Central.Application.ProductCatalog.Requests;
using Central.Domain.ProductCatalog;

namespace Central.Application.ProductCatalog.Services;

/// <summary>Application service coordinating Brand validation and persistence.</summary>
public sealed class BrandService(
    IBrandRepository brands,
    ICentralUnitOfWork unitOfWork)
{
    public async Task<Guid> CreateAsync(
        CreateBrandRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await brands.ExistsByCodeAsync(request.BrandCode, cancellationToken))
            throw new InvalidOperationException($"Brand code '{request.BrandCode}' is already in use.");

        var brand = Brand.Create(request.BrandCode, request.Name);
        brands.Add(brand);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return brand.Id;
    }
}
