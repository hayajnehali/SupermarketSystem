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
using Central.Domain.ProductCatalog.ProductCategories;
using Central.Domain.ProductCatalog.Products;
using Central.Domain.Procurement.PurchaseOrders;
using Central.Domain.Procurement.PurchaseOrderSequences;
using Central.Domain.Procurement.Suppliers;
using Central.Infrastructure.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Errors;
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

    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;
    private const int ConstraintViolation = 547;

    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductUnit> ProductUnits => Set<ProductUnit>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderSequence> PurchaseOrderSequences => Set<PurchaseOrderSequence>();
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
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CentralDbContext).Assembly);

        modelBuilder.ApplyEntityConventions<EntityBase>(x => x.RowVersion);
    }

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
        catch (DbUpdateConcurrencyException exception)
        {
            throw new PersistenceConflictException(
                PersistenceConflictException.ConcurrentChange,
                "The record was changed by another operation. Reload it and try again.", exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            throw new PersistenceConflictException(
                PersistenceConflictException.DuplicateValue, "A record with the same unique value already exists.", exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: ConstraintViolation })
        {
            throw new PersistenceConflictException(
                PersistenceConflictException.InvalidReference,
                "The change refers to a record that does not exist or is in use.", exception);
        }
    }

    private void ApplyAudit()
    {
        var now = clock.UtcNow.UtcDateTime;

        Audit.Apply(ChangeTracker, currentActor, now);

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
