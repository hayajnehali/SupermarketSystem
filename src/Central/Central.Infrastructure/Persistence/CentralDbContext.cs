using Central.Application.Abstractions;
using Central.Domain.Organization.BranchConnections;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.EmployeeSessions;
using Central.Domain.Organization.Permissions;
using Central.Domain.Organization.RegisteredDevices;
using Central.Domain.Organization.Roles;
using Central.Domain.ProductCatalog.Brands;
using Central.Domain.ProductCatalog.Countries;
using Central.Domain.ProductCatalog.ProductAttributeDefinitions;
using Central.Domain.ProductCatalog.ProductCategories;
using Central.Domain.ProductCatalog.Products;
using Central.Domain.Pricing.PriceVersions;
using Central.Domain.Procurement.BranchPurchaseReceipts;
using Central.Domain.Procurement.PurchaseOrders;
using Central.Domain.Procurement.PurchaseOrderSequences;
using Central.Domain.Procurement.PurchaseReceiptReviews;
using Central.Domain.Procurement.Suppliers;
using Central.Infrastructure.Identity;
using Central.Domain.Sales.BranchCashierShifts;
using Central.Domain.Sales.BranchSalesInvoices;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.ValueObjects;
using Supermarket.Infrastructure.Shared.Persistence;

namespace Central.Infrastructure.Persistence;

/// <summary>
/// يمثّل حدّ الوصول إلى قاعدة بيانات النظام المركزي؛ يربط EF Core بكيانات الكتالوج ويطبّق بيانات التدقيق قبل حفظ التغييرات، كما ينفّذ ICentralUnitOfWork.
/// </summary>
public sealed class CentralDbContext(
    DbContextOptions<CentralDbContext> options,
    ICurrentActor currentActor,
    IClock clock)
    : DbContext(options), ICentralUnitOfWork
{
    private static readonly AuditFields<EntityBase> Audit = new(
        x => x.CreatedAtUtc, x => x.CreatedByUserId, x => x.UpdatedAtUtc, x => x.UpdatedByUserId);


    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductUnit> ProductUnits => Set<ProductUnit>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderSequence> PurchaseOrderSequences => Set<PurchaseOrderSequence>();
    public DbSet<BranchPurchaseReceipt> BranchPurchaseReceipts => Set<BranchPurchaseReceipt>();
    public DbSet<PurchaseReceiptReview> PurchaseReceiptReviews => Set<PurchaseReceiptReview>();
    public DbSet<BranchSalesInvoice> BranchSalesInvoices => Set<BranchSalesInvoice>();
    public DbSet<BranchCashierShift> BranchCashierShifts => Set<BranchCashierShift>();
    public DbSet<PriceVersion> PriceVersions => Set<PriceVersion>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<BranchConnection> BranchConnections => Set<BranchConnection>();
    public DbSet<RegisteredDevice> RegisteredDevices => Set<RegisteredDevice>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeSession> EmployeeSessions => Set<EmployeeSession>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<decimal>().HavePrecision(18, 3);
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.ComplexProperties<LocalizedString>();
        configurationBuilder.ComplexProperties<ProductAttributeValue>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsExceptFor(typeof(CentralDbContext).Assembly, FeaturesWithoutServices);

        modelBuilder.ApplyEntityConventions<EntityBase>(x => x.RowVersion);
        RowVersions.Register(modelBuilder);
        NameSearch.Register(modelBuilder);
    }

    // The database holds only what the program uses. Each stage of the execution plan removes its own lines (TD-67).
    private static readonly Type[] FeaturesWithoutServices =
    [
        typeof(ProductAttribute),
        typeof(ProductAttributeDefinition),
        typeof(ProductMedia),
        typeof(ProductBranchAvailability)
    ];

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAudit();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAudit();
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateException exception) when (SaveConflicts.FindConflict(exception) is { } conflict)
        {
            throw conflict;
        }
    }

    private void ApplyAudit()
    {
        var now = clock.UtcNow.UtcDateTime;

        Audit.SetAuditFields(ChangeTracker, currentActor, now);

        foreach (var entry in ChangeTracker.Entries<Product>().Where(x => x.State == EntityState.Modified))
        {
            if (entry.Property(x => x.Status).OriginalValue == ProductStatus.Active
                && entry.Entity.Status == ProductStatus.Inactive)
            {
                entry.Property(x => x.DeactivatedAtUtc).CurrentValue = now;
                entry.Property(x => x.DeactivatedByUserId).CurrentValue = currentActor.RequireUserId();
            }
        }
    }
}
