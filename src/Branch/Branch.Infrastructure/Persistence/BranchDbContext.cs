using Branch.Domain.Inventory.InventoryBalances;
using Branch.Domain.Inventory.InventoryMovements;
using Branch.Domain.Inventory.InventoryQuarantines;
using Branch.Domain.Inventory.StockIncreaseRequests;
using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.Operations.ExpenseExecutions;
using Branch.Domain.Operations.ExpenseRequests;
using Branch.Domain.Organization.BranchAccessSnapshots;
using Branch.Domain.Organization.BranchClocks;
using Branch.Domain.Organization.BranchEmployeeSessions;
using Branch.Domain.Organization.OfflineCredentials;
using Branch.Domain.Pos.Payments.PaymentTransactions;
using Branch.Domain.Pos.Sales.InvoiceSequences;
using Branch.Domain.Pos.Sales.SalesInvoices;
using Branch.Domain.Pos.Shifts.CashierShifts;
using Branch.Domain.Pricing.BranchPriceVersions;
using Branch.Domain.Procurement.BranchPurchaseOrders;
using Branch.Domain.Procurement.PurchaseReceipts;
using Branch.Domain.Procurement.PurchaseRequests;
using Branch.Domain.ProductCatalog.BranchProducts;
using Branch.Domain.Synchronization.SyncCheckpoints;
using Branch.Domain.Synchronization.SyncRejections;
using Branch.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.ValueObjects;
using Supermarket.Infrastructure.Shared.Persistence;

namespace Branch.Infrastructure.Persistence;

/// <summary>
/// يمثّل حدّ الوصول إلى قاعدة بيانات الفرع، ويطبّق إعدادات تخزين مجاميع الفرع من طبقة البنية التحتية.
/// </summary>
public sealed class BranchDbContext(
    DbContextOptions<BranchDbContext> options,
    ICurrentActor currentActor,
    IClock clock)
    : DbContext(options), IBranchUnitOfWork
{
    private static readonly AuditFields<EntityBase> Audit = new(
        x => x.CreatedAtUtc, x => x.CreatedByUserId, x => x.UpdatedAtUtc, x => x.UpdatedByUserId);

    public DbSet<BranchAccessSnapshot> BranchAccessSnapshots => Set<BranchAccessSnapshot>();
    public DbSet<BranchEmployeeSession> BranchEmployeeSessions => Set<BranchEmployeeSession>();
    public DbSet<OfflineCredential> OfflineCredentials => Set<OfflineCredential>();
    public DbSet<BranchClock> BranchClocks => Set<BranchClock>();
    public DbSet<SyncCheckpoint> SyncCheckpoints => Set<SyncCheckpoint>();
    public DbSet<SyncRejection> SyncRejections => Set<SyncRejection>();
    public DbSet<BranchProduct> BranchProducts => Set<BranchProduct>();
    public DbSet<BranchPriceVersion> BranchPriceVersions => Set<BranchPriceVersion>();
    public DbSet<BranchPurchaseOrder> BranchPurchaseOrders => Set<BranchPurchaseOrder>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<InventoryBalance> InventoryBalances => Set<InventoryBalance>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<InventoryQuarantine> InventoryQuarantines => Set<InventoryQuarantine>();
    public DbSet<PurchaseReceipt> PurchaseReceipts => Set<PurchaseReceipt>();
    public DbSet<CashierShift> CashierShifts => Set<CashierShift>();
    public DbSet<InvoiceSequence> InvoiceSequences => Set<InvoiceSequence>();
    public DbSet<SalesInvoice> SalesInvoices => Set<SalesInvoice>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();
    public DbSet<ExpenseRequest> ExpenseRequests => Set<ExpenseRequest>();
    public DbSet<ExpenseExecution> ExpenseExecutions => Set<ExpenseExecution>();
    public DbSet<StockIncreaseRequest> StockIncreaseRequests => Set<StockIncreaseRequest>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<decimal>().HavePrecision(18, 3);
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.ComplexProperties<LocalizedString>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Promotions, composite products and printing are not built, so their parts of an invoice get no tables yet.
        modelBuilder.Ignore<SalesInvoiceDiscount>();
        modelBuilder.Ignore<SalesInvoiceDiscountLineAllocation>();
        modelBuilder.Ignore<CompositeSaleComponentIssue>();
        modelBuilder.Ignore<InvoicePrintRecord>();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BranchDbContext).Assembly);

        modelBuilder.ApplyEntityConventions<EntityBase>(x => x.RowVersion);
        RowVersions.Register(modelBuilder);
    }

    public void DiscardChanges() => ChangeTracker.Clear();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Audit.SetAuditFields(ChangeTracker, currentActor, clock.UtcNow.UtcDateTime);
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        Audit.SetAuditFields(ChangeTracker, currentActor, clock.UtcNow.UtcDateTime);
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateException exception) when (SaveConflicts.FindConflict(exception) is { } conflict)
        {
            throw conflict;
        }
    }
}
