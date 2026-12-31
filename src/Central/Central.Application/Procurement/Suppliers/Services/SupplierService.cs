using Central.Application.Abstractions;
using Central.Application.Procurement.Suppliers.Errors;
using Central.Application.Procurement.Suppliers.Models;
using Central.Application.Procurement.Suppliers.Repositories;
using Central.Application.Procurement.Suppliers.Requests;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Procurement.Suppliers;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Procurement.Suppliers.Services;

/// <summary>
/// ينسّق بيانات المورد واعتماده وإيقافه وجهات اتصاله وشروط الإرجاع، ثم يحفظ Aggregate مرة واحدة.
/// </summary>
public sealed class SupplierService(
    ISupplierRepository suppliers,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    RequestValidator validator)
{
    public async Task<Result<Guid>> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);

        var created = ApplicationResults.RunDomainAction(SupplierErrors.RuleViolation, () => Supplier.Create(
            request.SupplierCode, request.LegalName, request.Email, request.Phone, request.Address));
        if (!created.IsSuccess)
            return Result<Guid>.Failure(created.Errors);
        if (await suppliers.ExistsByCodeAsync(request.SupplierCode, cancellationToken))
            return Result<Guid>.Failure(SupplierErrors.CodeInUse(request.SupplierCode));

        suppliers.Add(created.Data);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(created.Data.Id) : Result<Guid>.Failure(commit.Errors);
    }

    public Task<Result> UpdateAsync(
        Guid supplierId, UpdateSupplierRequest request, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(supplierId, SupplierParts.None, request, supplier => supplier.UpdateDetails(
            request.LegalName, request.Email, request.Phone, request.Address), cancellationToken);

    public Task<Result> ApproveAsync(Guid supplierId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(supplierId, SupplierParts.None, supplier => supplier.Approve(actor.RequireUserId(), clock.UtcNow.UtcDateTime), cancellationToken);

    public Task<Result> SuspendAsync(
        Guid supplierId, SupplierSuspensionRequest request, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(supplierId, SupplierParts.None, request, supplier => supplier.Suspend(
            actor.RequireUserId(), clock.UtcNow.UtcDateTime, request.Reason), cancellationToken);

    public Task<Result> ReactivateAsync(Guid supplierId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(supplierId, SupplierParts.None, supplier => supplier.Reactivate(), cancellationToken);

    public Task<Result> AddContactAsync(
        Guid supplierId, SupplierContactRequest request, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(supplierId, SupplierParts.Contacts, request, supplier => supplier.AddContact(
            request.ContactName, request.Position, request.Phone, request.Email, request.IsPrimary), cancellationToken);

    public Task<Result> SetPrimaryContactAsync(Guid supplierId, Guid contactId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(supplierId, SupplierParts.Contacts, supplier => supplier.SetPrimaryContact(contactId), cancellationToken);

    public Task<Result> DeactivateContactAsync(Guid supplierId, Guid contactId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(supplierId, SupplierParts.Contacts, supplier => supplier.DeactivateContact(contactId), cancellationToken);

    public Task<Result> AddReturnTermsAsync(
        Guid supplierId, SupplierReturnTermsRequest request, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(supplierId, SupplierParts.ReturnTerms, request, supplier => supplier.AddReturnTerms(
            request.AcceptedReasons, request.ReturnWindowDays, request.GoodsConditionRequirements,
            request.PackagingRequirements, request.ExpiryRequirements, request.TransportCostResponsibility,
            request.CompensationMethod, request.EffectiveFromUtc, clock.UtcNow.UtcDateTime, actor.RequireUserId()),
            cancellationToken);

    private async Task<Result> LoadChangeAndSaveAsync<TRequest>(
        Guid supplierId, SupplierParts parts, TRequest request, Action<Supplier> change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess ? await LoadChangeAndSaveAsync(supplierId, parts, change, cancellationToken) : validation;
    }

    private async Task<Result> LoadChangeAndSaveAsync(
        Guid supplierId, SupplierParts parts, Action<Supplier> change, CancellationToken cancellationToken)
    {
        if (await suppliers.GetByIdAsync(supplierId, parts, cancellationToken) is not { } supplier)
            return Result.Failure(SupplierErrors.NotFound(supplierId));

        var changed = ApplicationResults.RunDomainAction(SupplierErrors.RuleViolation, () => change(supplier));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }
}
