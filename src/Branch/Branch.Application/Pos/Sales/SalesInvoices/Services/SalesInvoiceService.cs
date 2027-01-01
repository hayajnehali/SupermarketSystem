using Branch.Application.Abstractions;
using Branch.Application.Inventory;
using Branch.Application.Inventory.InventoryBalances.Repositories;
using Branch.Application.Inventory.InventoryBatches.Repositories;
using Branch.Application.Inventory.InventoryMovements.Models;
using Branch.Application.Inventory.InventoryMovements.Services;
using Branch.Application.Inventory.Stock.Errors;
using Branch.Application.Inventory.Warehouses.Repositories;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Pos.Payments.PaymentTransactions.Repositories;
using Branch.Application.Pos.Sales.InvoiceSequences.Repositories;
using Branch.Application.Pos.Sales.SalesInvoices.DTOs;
using Branch.Application.Pos.Sales.SalesInvoices.Errors;
using Branch.Application.Pos.Sales.SalesInvoices.Repositories;
using Branch.Application.Pos.Sales.SalesInvoices.Requests;
using Branch.Application.Pos.Shifts.CashierShifts.Errors;
using Branch.Application.Pos.Shifts.CashierShifts.Repositories;
using Branch.Application.Pricing.BranchPriceVersions.Repositories;
using Branch.Application.ProductCatalog.BranchProducts.Repositories;
using Branch.Domain.Inventory.InventoryMovements;
using Branch.Domain.Inventory.StockIssuing;
using Branch.Domain.Pos.Payments.PaymentTransactions;
using Branch.Domain.Pos.Sales.InvoiceSequences;
using Branch.Domain.Pos.Sales.SalesInvoices;
using Branch.Domain.Pos.Shifts.CashierShifts;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Errors;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Pos.Sales.SalesInvoices.Services;

/// <summary>
/// يكمل البيع نقداً في حفظ واحد: الفاتورة ورقمها، والدفعة، وخصم المخزون، وزيادة نقد الوردية (TD-66).
/// </summary>
public sealed class SalesInvoiceService(
    ISalesInvoiceRepository invoices,
    IInvoiceSequenceRepository sequences,
    IPaymentTransactionRepository payments,
    ICashierShiftRepository shifts,
    IBranchAccessSnapshotRepository snapshots,
    IBranchProductRepository products,
    IBranchPriceVersionRepository prices,
    IWarehouseRepository warehouses,
    IInventoryBatchRepository batches,
    IInventoryBalanceRepository balances,
    InventoryMovementRecorder recorder,
    IBranchUnitOfWork unitOfWork,
    ICurrentActor actor,
    IClock clock,
    RequestValidator validator)
{
    // Two registers that finish at the same moment need the same next number, and often the same stock.
    private const int MaxAttempts = 12;

    /// <summary>
    /// Sells the whole basket or nothing. When another operation changed the same records first, everything is read and
    /// checked again, so a second attempt can also end with a refusal, for example because the stock is gone.
    /// </summary>
    public async Task<Result<CompletedSaleResponse>> CompleteCashSaleAsync(CashSaleRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<CompletedSaleResponse>.Failure(validation.Errors);

        for (var attempt = 1; ; attempt++)
        {
            if (await FindCompletedSaleAsync(request.OperationId, cancellationToken) is { } completed)
                return Result<CompletedSaleResponse>.Success(completed);
            var sale = await TryCompleteCashSaleAsync(request, cancellationToken);
            if (sale.IsSuccess || attempt == MaxAttempts || !AnotherOperationWasFirst(sale.Errors))
                return sale;
            unitOfWork.DiscardChanges();
            await Task.Delay(Random.Shared.Next(5, 20 * attempt), cancellationToken);
        }
    }

    private async Task<Result<CompletedSaleResponse>> TryCompleteCashSaleAsync(CashSaleRequest request, CancellationToken cancellationToken)
    {
        var (employeeId, deviceId) = (actor.RequireEmployeeId(), actor.RequireDeviceId());
        if (await shifts.FindUnclosedByCashierAsync(employeeId, CashierShiftParts.None, cancellationToken) is not { } shift)
            return Result<CompletedSaleResponse>.Failure(CashierShiftErrors.NoOpenShift);
        if (shift.PosDeviceId != deviceId)
            return Result<CompletedSaleResponse>.Failure(CashierShiftErrors.OpenOnAnotherDevice);
        var access = await snapshots.GetActiveAsync(BranchAccessParts.None, cancellationToken)
            ?? throw new InvalidOperationException("The branch has no active access snapshot, so its code and time zone are unknown.");

        var now = clock.UtcNow.UtcDateTime;
        var branchDate = access.LocalDateAt(now);
        var priced = await ValidateAndPriceLinesAsync(request.Lines, employeeId, now, cancellationToken);
        if (!priced.IsSuccess)
            return Result<CompletedSaleResponse>.Failure(priced.Errors);
        var invoice = ApplicationResults.RunDomainAction(SalesInvoiceErrors.RuleViolation, () =>
        {
            var draft = SalesInvoice.CreateDraft(shift.Id, employeeId, deviceId, customerId: null, now, request.OperationId);
            foreach (var item in priced.Data)
                draft.AddLine(item);
            return draft;
        });
        if (!invoice.IsSuccess)
            return Result<CompletedSaleResponse>.Failure(invoice.Errors);
        if (invoice.Data.CalculatePayableAmount() <= 0)
            return Result<CompletedSaleResponse>.Failure(SalesInvoiceErrors.NothingToPay);
        var issued = await IssueStockAsync(invoice.Data, branchDate, now, cancellationToken);
        if (!issued.IsSuccess)
            return Result<CompletedSaleResponse>.Failure(issued.Errors);

        var sequence = await sequences.FindByYearAsync(branchDate.Year, cancellationToken);
        if (sequence is null)
            sequences.Add(sequence = InvoiceSequence.StartYear(branchDate.Year));
        var sold = ApplicationResults.RunDomainAction(SalesInvoiceErrors.RuleViolation, () =>
        {
            var payment = PayInCash(invoice.Data, request, employeeId, now);
            invoice.Data.Complete(access.BranchCode, sequence.SequenceYear, sequence.IssueNextNumber(), now);
            foreach (var (lineId, stock) in issued.Data)
                foreach (var batch in stock.GroupBy(x => x.Batch))
                    invoice.Data.RecordBatchIssue(lineId, batch.Key, batch.Sum(x => x.Quantity));
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashSale, payment.Amount, employeeId, now,
                request.OperationId, CashDrawerSourceType.Invoice, invoice.Data.Id);
            recorder.RecordMovement(InventoryMovementType.SaleIssue, InventorySources.SalesInvoice, invoice.Data.Id, request.OperationId,
                issued.Data.SelectMany(x => x.Stock).Select(x => new InventoryMovementLineInput(x.Batch, x.Quantity, SourceLocation: x.Location)));
            return payment;
        });
        if (!sold.IsSuccess)
            return Result<CompletedSaleResponse>.Failure(sold.Errors);

        invoices.Add(invoice.Data);
        payments.Add(sold.Data);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess
            ? Result<CompletedSaleResponse>.Success(ToResponse(invoice.Data, sold.Data))
            : Result<CompletedSaleResponse>.Failure(commit.Errors);
    }

    private async Task<Result<IReadOnlyList<SalesInvoiceLineItem>>> ValidateAndPriceLinesAsync(
        IReadOnlyList<CashSaleLineRequest> lines, Guid employeeId, DateTime now, CancellationToken cancellationToken)
    {
        var known = await products.GetByProductIdsAsync([.. lines.Select(x => x.ProductId).Distinct()], cancellationToken);
        var currentPrices = await prices.GetEffectiveUnitPricesAsync([.. lines.Select(x => x.ProductUnitId).Distinct()], now, cancellationToken);

        var items = new List<SalesInvoiceLineItem>(lines.Count);
        var errors = new List<Error>();
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            string Field(string name) => $"{nameof(CashSaleRequest.Lines)}[{index}].{name}";
            if (!known.TryGetValue(line.ProductId, out var product) || !product.IsActive
                || product.Units.SingleOrDefault(x => x.ProductUnitId == line.ProductUnitId) is not { IsActive: true, IsSellable: true } unit)
                errors.Add(SalesInvoiceErrors.NotForSale(Field(nameof(line.ProductUnitId))));
            else if (decimal.Round(line.Quantity, unit.QuantityPrecision) != line.Quantity)
                errors.Add(StockErrors.QuantityTooPrecise(Field(nameof(line.Quantity)), unit.QuantityPrecision));
            else if (unit.IsWeightBased && line.WeightSource is null)
                errors.Add(SalesInvoiceErrors.WeightSourceRequired(Field(nameof(line.WeightSource))));
            else if (!unit.IsWeightBased && line.WeightSource is not null)
                errors.Add(SalesInvoiceErrors.WeightSourceNotAllowed(Field(nameof(line.WeightSource))));
            else if (!currentPrices.TryGetValue(line.ProductUnitId, out var price))
                errors.Add(SalesInvoiceErrors.NoPrice(Field(nameof(line.ProductUnitId))));
            else if (price != line.DisplayedUnitPrice)
                errors.Add(SalesInvoiceErrors.PriceChanged(Field(nameof(line.DisplayedUnitPrice)), price));
            else if (product.GetFactorToBaseUnit(unit.ProductUnitId, now) is not { } factor)
                errors.Add(SalesInvoiceErrors.NoConversion(Field(nameof(line.ProductUnitId))));
            else if (!product.HasBaseUnitPrecision(line.Quantity * factor) || line.Quantity * factor > InventoryLimits.MaxQuantity)
                errors.Add(SalesInvoiceErrors.InexactConversion(Field(nameof(line.Quantity))));
            else
                items.Add(new SalesInvoiceLineItem(product.ProductId, unit.ProductUnitId, product.Sku, product.Name, unit.Name, unit.Code,
                    line.Quantity, factor, price, line.WeightSource, line.WeightSource == WeightSource.Manual ? employeeId : null));
        }

        return errors.Count == 0
            ? Result<IReadOnlyList<SalesInvoiceLineItem>>.Success(items)
            : Result<IReadOnlyList<SalesInvoiceLineItem>>.Failure(errors);
    }

    private async Task<Result<IReadOnlyList<(Guid LineId, IReadOnlyList<IssuedStock> Stock)>>> IssueStockAsync(
        SalesInvoice invoice, DateOnly branchDate, DateTime now, CancellationToken cancellationToken)
    {
        var onHand = await balances.GetOnHandByProductsAsync([.. invoice.Lines.Select(x => x.ProductId).Distinct()], cancellationToken);
        var stock = new SellableStock(onHand,
            await batches.GetByIdsAsync([.. onHand.Select(x => x.InventoryBatchId).Distinct()], cancellationToken),
            await warehouses.GetByLocationIdsAsync([.. onHand.Select(x => x.WarehouseLocationId).Distinct()], cancellationToken));

        var issued = new List<(Guid, IReadOnlyList<IssuedStock>)>();
        var errors = new List<Error>();
        foreach (var line in invoice.Lines)
        {
            var taken = ApplicationResults.RunDomainAction(StockErrors.RuleViolation,
                () => stock.Issue(line.ProductId, line.BaseQuantity, branchDate, now));
            if (taken.IsSuccess)
                issued.Add((line.Id, taken.Data));
            else
                errors.AddRange(taken.Errors.Select(x => x with
                {
                    Field = $"{nameof(CashSaleRequest.Lines)}[{line.LineNumber - 1}].{nameof(CashSaleLineRequest.Quantity)}"
                }));
        }
        return errors.Count == 0
            ? Result<IReadOnlyList<(Guid, IReadOnlyList<IssuedStock>)>>.Success(issued)
            : Result<IReadOnlyList<(Guid, IReadOnlyList<IssuedStock>)>>.Failure(errors);
    }

    private PaymentTransaction PayInCash(SalesInvoice invoice, CashSaleRequest request, Guid employeeId, DateTime now)
    {
        var payment = PaymentTransaction.InitiatePos(actor.RequireBranchId(), invoice.CashierShiftId, invoice.PosDeviceId,
            PaymentMethodIds.Cash, invoice.Id, invoice.CalculatePayableAmount(), invoice.CurrencyCode, request.OperationId, now);
        payment.ConfirmCash(employeeId, request.CashReceivedAmount!.Value, now);
        invoice.AddConfirmedPaymentAllocation(payment, payment.Amount, now, request.OperationId);
        return payment;
    }

    private async Task<CompletedSaleResponse?> FindCompletedSaleAsync(Guid operationId, CancellationToken cancellationToken)
        => await invoices.FindByOperationAsync(operationId, cancellationToken) is { } invoice
            ? ToResponse(invoice, (await payments.GetByInvoiceAsync(invoice.Id, cancellationToken)).Single())
            : null;

    private static CompletedSaleResponse ToResponse(SalesInvoice invoice, PaymentTransaction payment)
        => new(invoice.Id, invoice.InvoiceNumber, invoice.CompletedAtUtc!.Value, invoice.FinalAmount,
            payment.CashReceivedAmount!.Value, payment.CashReceivedAmount.Value - payment.Amount);

    // A duplicate is the same operation from a parallel request, or the first invoice number of a year.
    private static bool AnotherOperationWasFirst(IReadOnlyList<Error> errors)
        => errors.Any(x => x.Code is PersistenceConflictException.ConcurrentChange or PersistenceConflictException.DuplicateValue);
}
