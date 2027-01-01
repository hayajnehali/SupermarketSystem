using Branch.Application.Organization.AccessSnapshots.Services;
using Branch.Application.Organization.BranchClocks.Services;
using Branch.Application.Pos.Sales.SalesInvoices.Services;
using Branch.Application.Pos.Shifts.CashierShifts.Services;
using Branch.Application.Pricing.BranchPriceVersions.Services;
using Branch.Application.Procurement.BranchPurchaseOrders.Services;
using Branch.Application.Procurement.PurchaseReceipts.Services;
using Branch.Application.ProductCatalog.BranchProducts.Services;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Worker.Synchronization;

/// <summary>
/// يستلم من المركز كل دقيقة وصول الموظفين والمنتجات والأسعار وأوامر الشراء، ثم يرسل إليه الاستلامات والفواتير والورديات ويستلم قراراته؛ فشل خطوة لا يوقف غيرها، وتبقى آخر بيانات محفوظة كما هي.
/// </summary>
internal sealed class SynchronizationWorker(IServiceScopeFactory scopes, ILogger<SynchronizationWorker> logger) : BackgroundService
{
    /// <summary>The recorded actor of these writes, because no employee is signed in.</summary>
    public static readonly Guid ActorId = new("de910000-0000-4000-8000-000000000002");

    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            await RecordClockAsync(stoppingToken);
            // Access comes first, because it tells this server which branch it is. Products come before the orders
            // that refer to them.
            await RunStepUntilNoMorePagesAsync("access snapshots", CopyAccessFromCentralAsync, stoppingToken);
            await RunStepUntilNoMorePagesAsync("products", (services, token) =>
                services.GetRequiredService<BranchProductSyncService>().CopyProductsFromCentralAsync(token), stoppingToken);
            await RunStepUntilNoMorePagesAsync("prices", (services, token) =>
                services.GetRequiredService<BranchPriceSyncService>().CopyPricesFromCentralAsync(token), stoppingToken);
            await RunStepUntilNoMorePagesAsync("purchase orders", (services, token) =>
                services.GetRequiredService<BranchPurchaseOrderSyncService>().CopyPurchaseOrdersFromCentralAsync(token), stoppingToken);
            await RunStepUntilNoMorePagesAsync("purchase receipts", (services, token) =>
                services.GetRequiredService<PurchaseReceiptSyncService>().SendReceiptsToCentralAsync(token), stoppingToken);
            await RunStepUntilNoMorePagesAsync("receipt decisions", (services, token) =>
                services.GetRequiredService<PurchaseReceiptSyncService>().CopyExcessDecisionsFromCentralAsync(token), stoppingToken);
            // Invoices come before the shifts that they belong to, so Central can compare their cash at once.
            await RunStepUntilNoMorePagesAsync("sales invoices", (services, token) =>
                services.GetRequiredService<SalesInvoiceSyncService>().SendInvoicesToCentralAsync(token), stoppingToken);
            await RunStepUntilNoMorePagesAsync("cashier shifts", (services, token) =>
                services.GetRequiredService<CashierShiftSyncService>().SendShiftsToCentralAsync(token), stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    // First, and also without Central: an offline sign-in needs a clock that is watched (TD-65).
    private async Task RecordClockAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<BranchClockService>().RecordSeenTimeAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "The time of this server could not be recorded.");
        }
    }

    /// <summary>Runs a step until it has nothing more to exchange.</summary>
    private async Task RunStepUntilNoMorePagesAsync(
        string subject, Func<IServiceProvider, CancellationToken, Task<Result<SyncPageResult>>> step, CancellationToken cancellationToken)
    {
        try
        {
            bool hasMore;
            do
            {
                // Every page has its own DbContext, so a long first synchronization does not track every product.
                await using var scope = scopes.CreateAsyncScope();
                var result = await step(scope.ServiceProvider, cancellationToken);
                if (!result.IsSuccess)
                    logger.LogWarning("The {Subject} were not synchronized: {Reason}", subject, result.Errors[0].Description);
                else if (result.Data.Count > 0)
                    logger.LogInformation("Synchronized {Count} changed {Subject}.", result.Data.Count, subject);
                if (result.IsSuccess)
                    foreach (var rejected in result.Data.Rejected)
                        logger.LogError("One of the {Subject} was refused until it is corrected. Record {RecordId}: {Reason}", subject, rejected.RecordId, rejected.Reason);
                hasMore = result.IsSuccess && result.Data.HasMore;
            }
            while (hasMore);
        }
        catch (Exception exception) when (exception is not (OperationCanceledException or OptionsValidationException))
        {
            // One bad answer or a database that is restarting must not end the synchronization for good.
            logger.LogError(exception, "The answer about {Subject} could not be processed. The stored data did not change.", subject);
        }
    }

    private static async Task<Result<SyncPageResult>> CopyAccessFromCentralAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var result = await services.GetRequiredService<AccessSnapshotService>().CopyAccessSnapshotFromCentralAsync(cancellationToken);
        return result.IsSuccess
            ? Result<SyncPageResult>.Success(new SyncPageResult(result.Data == AccessSnapshotOutcome.Activated ? 1 : 0, false, []))
            : Result<SyncPageResult>.Failure(result.Errors);
    }
}
