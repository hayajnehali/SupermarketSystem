using Central.Application.Abstractions;
using Central.Application.Sales.BranchSalesInvoices.Repositories;
using Central.Domain.Sales.BranchSalesInvoices;
using Supermarket.Application.Shared.Results;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchOperations;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Sales.BranchSalesInvoices.Services;

/// <summary>
/// يحفظ فواتير الفرع المتصل؛ الفاتورة المكررة لا تُحفظ مرتين، وما فيه مشكلة يُحفظ مع تنبيه لأن الزبون دفع فعلاً (BRC-49).
/// </summary>
public sealed class BranchSalesInvoiceUploadService(
    IBranchSalesInvoiceRepository invoices, ICentralUnitOfWork unitOfWork, ICurrentActor actor)
{
    public async Task<Result<UploadResponse>> StoreInvoicesAsync(
        UploadRequest<SalesInvoiceContent> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var branchId = actor.RequireBranchId();
        var stored = await invoices.GetStoredNumbersAsync(
            branchId, [.. request.Items.Select(x => x.SalesInvoiceId)], [.. request.Items.Select(x => x.InvoiceNumber)], cancellationToken);
        var productsByUnit = await invoices.GetProductsByUnitAsync(
            [.. request.Items.SelectMany(x => x.Lines).Select(x => x.ProductUnitId).Distinct()], cancellationToken);
        var branchByInvoice = stored.ToDictionary(x => x.SalesInvoiceId, x => x.BranchId);
        var usedNumbers = stored.Where(x => x.BranchId == branchId).Select(x => x.InvoiceNumber).ToHashSet(StringComparer.Ordinal);

        var refused = new List<RefusedRecord>();
        foreach (var item in request.Items)
        {
            try
            {
                if (branchByInvoice.TryGetValue(item.SalesInvoiceId, out var owner))
                {
                    if (owner != branchId)
                        throw new ArgumentException("The invoice belongs to another branch.");
                    continue;
                }

                var issues = SalesInvoiceIssues.None;
                if (usedNumbers.Contains(item.InvoiceNumber))
                    issues |= SalesInvoiceIssues.DuplicateNumber;
                if (item.Lines.Any(x => !productsByUnit.TryGetValue(x.ProductUnitId, out var productId) || productId != x.ProductId))
                    issues |= SalesInvoiceIssues.UnknownProduct;
                invoices.Add(CreateInvoice(branchId, item, issues));
                branchByInvoice.Add(item.SalesInvoiceId, branchId);
                usedNumbers.Add(item.InvoiceNumber);
            }
            // Only this record is wrong, so the others of the page are stored.
            catch (ArgumentException exception)
            {
                refused.Add(new RefusedRecord(item.SalesInvoiceId, exception.Message));
            }
        }

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess
            ? Result<UploadResponse>.Success(new UploadResponse(refused))
            : Result<UploadResponse>.Failure(commit.Errors);
    }

    private static BranchSalesInvoice CreateInvoice(Guid branchId, SalesInvoiceContent item, SalesInvoiceIssues issues)
        => BranchSalesInvoice.CreateFromBranch(branchId,
            new BranchSalesInvoiceDetails(item.SalesInvoiceId, item.InvoiceNumber, item.SequenceYear, item.SequenceNumber, item.CashierShiftId,
                item.CashierEmployeeId, item.PosDeviceId, item.CompletedAtUtc, item.CurrencyCode, item.SubtotalAmount, item.DiscountAmount, item.TotalAmount),
            [.. item.Lines.Select(x => new BranchSalesInvoiceItem(x.LineNumber, x.ProductId, x.ProductUnitId, x.Sku,
                new LocalizedString(x.ProductNameAr, x.ProductNameEn), new LocalizedString(x.UnitNameAr, x.UnitNameEn), x.UnitCode, x.Quantity,
                x.BaseQuantity, x.UnitPrice, x.DiscountAmount, x.NetLineAmount, x.CostAmount, x.IsWeightTypedIn))],
            [.. item.Payments.Select(x => new BranchInvoicePaymentItem(x.PaymentTransactionId, x.PaymentMethodId, x.Amount, x.CashReceivedAmount))],
            issues);
}
