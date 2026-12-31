using Central.Application.Abstractions;
using Central.Application.Procurement.PurchaseOrders.Errors;
using Central.Application.Procurement.PurchaseOrders.Models;
using Central.Application.Procurement.PurchaseOrders.Repositories;
using Central.Application.Procurement.PurchaseOrders.Requests;
using Central.Application.Procurement.PurchaseOrderSequences.Repositories;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Procurement.PurchaseOrders;
using Central.Domain.Procurement.PurchaseOrderSequences;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Procurement.PurchaseOrders.Services;

/// <summary>
/// ينسّق إنشاء أمر الشراء وترقيمه وتعديله واعتماده وإلغاءه؛ يكمل سعر البند من سعر المورد الحالي عند عدم إدخاله.
/// </summary>
public sealed class PurchaseOrderService(
    IPurchaseOrderRepository orders,
    IPurchaseOrderSequenceRepository sequences,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    RequestValidator validator)
{
    public async Task<Result<Guid>> CreateAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);

        var resolved = await ValidateAndBuildLinesAsync(request.SupplierId, request.BranchId, request.Lines, cancellationToken);
        if (!resolved.IsSuccess)
            return Result<Guid>.Failure(resolved.Errors);

        var sequence = await sequences.GetByYearAsync(request.OrderDate.Year, cancellationToken);
        var created = ApplicationResults.RunDomainAction(PurchaseOrderErrors.RuleViolation, () =>
        {
            if (sequence is null)
            {
                sequence = PurchaseOrderSequence.Create(request.OrderDate.Year);
                sequences.Add(sequence);
            }

            return PurchaseOrder.Create(
                sequence.IssueNext(), request.SupplierId, resolved.Data.SupplierIsApproved, request.BranchId,
                request.OrderDate, request.ExpectedDeliveryDate, request.Terms, resolved.Data.Items);
        });
        if (!created.IsSuccess)
            return Result<Guid>.Failure(created.Errors);

        orders.Add(created.Data);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(created.Data.Id) : Result<Guid>.Failure(commit.Errors);
    }

    public Task<Result> UpdateAsync(
        Guid purchaseOrderId, UpdatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
        => ReplaceLinesAndSaveAsync(purchaseOrderId, request, x => x.Lines, (order, resolved) => order.UpdateDraft(
            request.ExpectedDeliveryDate, request.Terms, resolved.Items, clock.UtcNow.UtcDateTime), cancellationToken);

    public Task<Result> AmendAsync(
        Guid purchaseOrderId, PurchaseOrderAmendmentRequest request, CancellationToken cancellationToken = default)
        => ReplaceLinesAndSaveAsync(purchaseOrderId, request, x => x.Lines, (order, resolved) => order.Amend(
            actor.RequireUserId(), clock.UtcNow.UtcDateTime, resolved.SupplierIsApproved, resolved.Items), cancellationToken);

    /// <summary>A draft can wait for days, so its supplier, branch and products are checked again.</summary>
    public async Task<Result> ApproveAsync(Guid purchaseOrderId, CancellationToken cancellationToken = default)
    {
        if (await orders.GetWithLinesAsync(purchaseOrderId, cancellationToken) is not { } order)
            return Result.Failure(PurchaseOrderErrors.NotFound(purchaseOrderId));

        var now = clock.UtcNow.UtcDateTime;
        var unitIds = order.Lines.Select(x => x.ProductUnitId).ToHashSet();
        if (await orders.GetReferencesAsync(order.SupplierId, order.BranchId, unitIds, now, cancellationToken) is not { } references)
            return Result.Failure(PurchaseOrderErrors.SupplierNotFound);

        var changed = ApplicationResults.RunDomainAction(PurchaseOrderErrors.RuleViolation,
            () => order.Approve(actor.RequireUserId(), now, references.SupplierIsApproved));
        if (!changed.IsSuccess)
            return changed;
        if (!references.BranchIsActive)
            return Result.Failure(PurchaseOrderErrors.BranchNotAvailable);
        if (references.Units.Count != unitIds.Count)
            return Result.Failure(PurchaseOrderErrors.LineNotAvailable);

        return await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task<Result> CancelAsync(
        Guid purchaseOrderId, PurchaseOrderCancellationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (await orders.GetByIdAsync(purchaseOrderId, cancellationToken) is not { } order)
            return Result.Failure(PurchaseOrderErrors.NotFound(purchaseOrderId));

        var changed = ApplicationResults.RunDomainAction(PurchaseOrderErrors.RuleViolation,
            () => order.Cancel(actor.RequireUserId(), clock.UtcNow.UtcDateTime, request.Reason));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    private async Task<Result> ReplaceLinesAndSaveAsync<TRequest>(
        Guid purchaseOrderId, TRequest request, Func<TRequest, IReadOnlyList<PurchaseOrderLineRequest>> lines,
        Action<PurchaseOrder, ResolvedLines> change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (await orders.GetWithLinesAsync(purchaseOrderId, cancellationToken) is not { } order)
            return Result.Failure(PurchaseOrderErrors.NotFound(purchaseOrderId));

        var resolved = await ValidateAndBuildLinesAsync(order.SupplierId, order.BranchId, lines(request), cancellationToken);
        if (!resolved.IsSuccess)
            return resolved;

        var changed = ApplicationResults.RunDomainAction(PurchaseOrderErrors.RuleViolation, () => change(order, resolved.Data));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    private async Task<Result<ResolvedLines>> ValidateAndBuildLinesAsync(
        Guid supplierId, Guid branchId, IReadOnlyList<PurchaseOrderLineRequest> lines, CancellationToken cancellationToken)
    {
        var unitIds = lines.Select(x => x.ProductUnitId).ToHashSet();
        var references = await orders.GetReferencesAsync(
            supplierId, branchId, unitIds, clock.UtcNow.UtcDateTime, cancellationToken);
        if (references is null)
            return Result<ResolvedLines>.Failure(PurchaseOrderErrors.SupplierNotFound);
        if (!references.BranchIsActive)
            return Result<ResolvedLines>.Failure(PurchaseOrderErrors.BranchNotAvailable);

        var units = references.Units.ToDictionary(x => x.ProductUnitId);
        var items = new List<PurchaseOrderItem>(lines.Count);
        var errors = new List<Error>();
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            if (!units.TryGetValue(line.ProductUnitId, out var unit) || unit.ProductId != line.ProductId)
                errors.Add(PurchaseOrderErrors.ProductNotAvailable(index));
            else if (decimal.Round(line.OrderedQuantity, unit.QuantityPrecision) != line.OrderedQuantity)
                errors.Add(PurchaseOrderErrors.QuantityTooPrecise(index, unit.QuantityPrecision));
            else if ((line.UnitPurchasePrice ?? unit.CurrentPrice) is not { } price)
                errors.Add(PurchaseOrderErrors.PriceRequired(index));
            else
                items.Add(new PurchaseOrderItem(
                    line.ProductId, line.ProductUnitId, line.OrderedQuantity, price, unit.SupplierProductCode,
                    unit.QuantityPrecision));
        }

        return errors.Count == 0
            ? Result<ResolvedLines>.Success(new ResolvedLines(references.SupplierIsApproved, items))
            : Result<ResolvedLines>.Failure(errors);
    }

    private sealed record ResolvedLines(bool SupplierIsApproved, IReadOnlyCollection<PurchaseOrderItem> Items);
}
