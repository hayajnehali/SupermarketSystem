using Branch.Domain.Inventory.Quarantines;
using Branch.Domain.Inventory.Reservations;
using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Branch.Infrastructure.Persistence;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من إبقاء إعدادات العزل وطلبات الإتلاف وحجوزات المخزون على عقود الفيزياء المعتمدة.
/// </summary>
public sealed class BranchInventoryQuarantineAndReservationSqlServerTests
{
    private static readonly string[] ApprovedCheckNames =
    [
        "CK_InventoryQuarantines_Quantity_Positive",
        "CK_InventoryQuarantines_QuarantineReason_Code",
        "CK_InventoryQuarantines_QuarantineStatus_Code",
        "CK_InventoryDisposalRequests_RequestStatus_Code",
        "CK_InventoryDisposalRequestLines_RequestedQuantity_Positive",
        "CK_StockReservations_ReservationStatus_Code",
        "CK_StockReservations_ReleaseReason_Code",
        "CK_StockReservations_RequestedQuantity_Positive",
        "CK_StockReservations_Quantity_Positive",
        "CK_StockReservations_BaseUnitConversionFactorSnapshot_Positive",
        "CK_StockReservations_BaseQuantity_Conversion_Consistent",
        "CK_StockReservationAllocations_AllocatedQuantity_Positive"
    ];

    [Fact]
    public async Task Approved_Check_Constraints_And_No_Action_Foreign_Keys_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchQuarantineContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var tables = await database.QueryAsync(
            "SELECT name AS Name FROM sys.tables WHERE name IN (" +
            "'InventoryQuarantines', 'InventoryDisposalRequests', 'InventoryDisposalRequestLines', " +
            "'StockReservations', 'StockReservationAllocations')");
        Assert.Equal(5, tables.Count);

        var checkNames = await database.QueryAsync(
            "SELECT name AS Name FROM sys.check_constraints WHERE name IN (" +
            string.Join(", ", ApprovedCheckNames.Select(name => $"'{name}'")) + ")");
        Assert.Equal(ApprovedCheckNames.Length, checkNames.Count);

        var foreignKeys = await database.QueryAsync(
            "SELECT fk.name AS Name, fk.delete_referential_action_desc AS [Action] FROM sys.foreign_keys AS fk " +
            "WHERE fk.parent_object_id IN (" +
            "OBJECT_ID('inventory.InventoryQuarantines'), " +
            "OBJECT_ID('inventory.InventoryDisposalRequestLines'), " +
            "OBJECT_ID('inventory.StockReservations'), " +
            "OBJECT_ID('inventory.StockReservationAllocations'))");
        Assert.Equal(13, foreignKeys.Count);
        Assert.All(foreignKeys, foreignKey => Assert.Equal("NO_ACTION", foreignKey["Action"]));

        var reservationKey = await database.QueryAsync(
            "SELECT name AS Name FROM sys.key_constraints " +
            "WHERE parent_object_id = OBJECT_ID('inventory.StockReservations') AND name = " +
            "'AK_StockReservations_Reservation_Product_Unit'");
        Assert.Single(reservationKey);

        var seed = await SeedAsync(context, clock);
        var quarantine = await CreateQuarantineAsync(context, seed, clock);
        await context.SaveChangesAsync();

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "UPDATE inventory.InventoryQuarantines SET QuarantineStatus = 9 " +
            $"WHERE InventoryQuarantineId = '{quarantine.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "UPDATE inventory.InventoryQuarantines SET Quantity = 0 " +
            $"WHERE InventoryQuarantineId = '{quarantine.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "DELETE FROM inventory.InventoryBatches WHERE InventoryBatchId = '" + seed.Batch.Id + "'"));
    }

    [Fact]
    public async Task Quarantine_Disposal_Request_And_Reservation_Should_Roundtrip()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchQuarantineModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 20, 11, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var seed = await SeedAsync(context, clock);
        var now = clock.UtcNow.UtcDateTime;

        var quarantine = await CreateQuarantineAsync(context, seed, clock);
        var request = InventoryDisposalRequest.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            now,
            "Disposal of damaged stock",
            [new InventoryDisposalRequestLineInput(quarantine.Id, seed.Batch.Id, 4m)]);
        context.Set<InventoryDisposalRequest>().Add(request);

        var reservation = StockReservation.CreatePending(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            seed.ProductId,
            seed.BaseUnitId,
            seed.RequestedUnitId,
            requestedQuantity: 3m,
            baseUnitConversionFactorSnapshot: 2m,
            conversionEffectiveFromUtc: now.AddHours(-1),
            requestedAtUtc: now,
            operationId: Guid.NewGuid());
        reservation.Accept(
            [new StockReservationAllocationInput(seed.Batch, seed.Warehouse, seed.Location, 6m)],
            acceptedAtUtc: now.AddMinutes(1),
            branchLocalBusinessDate: DateOnly.FromDateTime(now));
        context.Set<StockReservation>().Add(reservation);

        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var storedRequest = await context.Set<InventoryDisposalRequest>()
            .Include(x => x.Lines)
            .SingleAsync(x => x.Id == request.Id);
        Assert.Equal(InventoryDisposalRequestStatus.Submitted, storedRequest.Status);
        var storedLine = Assert.Single(storedRequest.Lines);
        Assert.Equal(quarantine.Id, storedLine.InventoryQuarantineId);
        Assert.Equal(seed.Batch.Id, storedLine.InventoryBatchId);
        Assert.Equal(4m, storedLine.RequestedQuantity);

        var storedReservation = await context.Set<StockReservation>()
            .Include(x => x.Allocations)
            .SingleAsync(x => x.Id == reservation.Id);
        Assert.Equal(StockReservationStatus.Accepted, storedReservation.Status);
        Assert.Equal(6m, storedReservation.Quantity);
        Assert.Equal(now.AddMinutes(1), storedReservation.AcceptedAtUtc);
        var storedAllocation = Assert.Single(storedReservation.Allocations);
        Assert.Equal(6m, storedAllocation.AllocatedQuantity);

        var allocationRow = Assert.Single(await database.QueryAsync(
            "SELECT ProductId AS ProductId, ProductUnitId AS ProductUnitId FROM inventory.StockReservationAllocations " +
            $"WHERE StockReservationAllocationId = '{storedAllocation.Id}'"));
        Assert.Equal(seed.ProductId, allocationRow["ProductId"]);
        Assert.Equal(seed.BaseUnitId, allocationRow["ProductUnitId"]);

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "UPDATE inventory.StockReservations SET Quantity = Quantity + 1 " +
            $"WHERE StockReservationId = '{reservation.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "UPDATE inventory.InventoryDisposalRequestLines SET RequestedQuantity = 0 " +
            $"WHERE InventoryDisposalRequestId = '{request.Id}'"));

        var duplicate = StockReservation.CreatePending(
            reservation.OnlineOrderReservationId,
            reservation.OnlineOrderId,
            reservation.OnlineOrderLineId,
            seed.ProductId,
            seed.BaseUnitId,
            seed.BaseUnitId,
            requestedQuantity: 1m,
            baseUnitConversionFactorSnapshot: 1m,
            conversionEffectiveFromUtc: null,
            requestedAtUtc: now,
            operationId: Guid.NewGuid());
        context.Set<StockReservation>().Add(duplicate);
        await AssertSqlErrorAsync(2601, () => context.SaveChangesAsync());
    }

    private static BranchDbContext CreateContext(SqlServer2025TestDatabase database, FixedClock clock) =>
        new(new DbContextOptionsBuilder<BranchDbContext>()
            .UseSqlServer(database.ConnectionString)
            .Options, clock);

    private static async Task<InventoryQuarantine> CreateQuarantineAsync(
        BranchDbContext context,
        Seed seed,
        FixedClock clock)
    {
        var quarantine = InventoryQuarantine.Create(
            seed.Batch.Id,
            seed.Location.Id,
            4m,
            InventoryQuarantineReason.Other,
            Guid.NewGuid(),
            clock.UtcNow.UtcDateTime,
            "Damaged in transit");
        context.Set<InventoryQuarantine>().Add(quarantine);
        await context.SaveChangesAsync();
        return quarantine;
    }

    /// <summary>
    /// يزرع نسخ الكتالوج والمستودع والدفعة التي يشير إليها العزل والحجز محلياً قبل اختبار الإبقاء.
    /// </summary>
    private static async Task<Seed> SeedAsync(BranchDbContext context, FixedClock clock)
    {
        var now = clock.UtcNow.UtcDateTime;

        var category = New<BranchProductCategoryProjection>();
        Set(category, nameof(BranchProductCategoryProjection.ProductCategoryId), Guid.NewGuid());
        Set(category, nameof(BranchProductCategoryProjection.CategoryCode), "CAT-PHASE9");
        Set(category, nameof(BranchProductCategoryProjection.NameAr), "قسم اختبار المرحلة التاسعة");
        Set(category, nameof(BranchProductCategoryProjection.NameEn), "Phase 9 test category");
        Set(category, nameof(BranchProductCategoryProjection.IsActive), true);
        context.Set<BranchProductCategoryProjection>().Add(category);
        SetAudit(context, category, now);

        var productId = Guid.NewGuid();
        var product = New<BranchProductProjection>();
        Set(product, nameof(BranchProductProjection.ProductId), productId);
        Set(product, nameof(BranchProductProjection.SKU), "SKU-PHASE9");
        Set(product, nameof(BranchProductProjection.NameAr), "منتج اختبار المرحلة التاسعة");
        Set(product, nameof(BranchProductProjection.NameEn), "Phase 9 test product");
        Set(product, nameof(BranchProductProjection.ProductCategoryId), category.ProductCategoryId);
        Set(product, nameof(BranchProductProjection.ProductStatus), (byte)1);
        Set(product, nameof(BranchProductProjection.RequiresExpiryTracking), false);
        context.Set<BranchProductProjection>().Add(product);
        SetAudit(context, product, now);

        var baseUnitId = Guid.NewGuid();
        var baseUnit = NewUnit(productId, baseUnitId, "BASE", "وحدة الأساس", "Base unit", isInventoryBaseUnit: true);
        context.Set<BranchProductUnitProjection>().Add(baseUnit);
        SetAudit(context, baseUnit, now);

        var requestedUnitId = Guid.NewGuid();
        var requestedUnit = NewUnit(productId, requestedUnitId, "PACK", "العبوة", "Pack unit", isInventoryBaseUnit: false);
        context.Set<BranchProductUnitProjection>().Add(requestedUnit);
        SetAudit(context, requestedUnit, now);

        var warehouse = Warehouse.Create("PHASE9", "مستودع المرحلة التاسعة");
        var locationId = warehouse.AddLocation("A-1", "الممر أ", WarehouseLocationType.SalesFloor, isSellableLocation: true);
        context.Warehouses.Add(warehouse);

        var batch = InventoryBatch.Create(
            productId,
            baseUnitId,
            warehouse.Id,
            now,
            originalQuantity: 100m,
            unitCost: 2.5m,
            requiresExpiryTracking: false,
            batchCode: "BATCH-PHASE9");
        context.Set<InventoryBatch>().Add(batch);

        await context.SaveChangesAsync();

        var location = warehouse.Locations.Single(x => x.Id == locationId);
        return new Seed(warehouse, location, batch, productId, baseUnitId, requestedUnitId);
    }

    private static BranchProductUnitProjection NewUnit(
        Guid productId,
        Guid productUnitId,
        string unitCode,
        string unitNameAr,
        string unitNameEn,
        bool isInventoryBaseUnit)
    {
        var unit = New<BranchProductUnitProjection>();
        Set(unit, nameof(BranchProductUnitProjection.ProductUnitId), productUnitId);
        Set(unit, nameof(BranchProductUnitProjection.ProductId), productId);
        Set(unit, nameof(BranchProductUnitProjection.UnitCode), unitCode);
        Set(unit, nameof(BranchProductUnitProjection.UnitNameAr), unitNameAr);
        Set(unit, nameof(BranchProductUnitProjection.UnitNameEn), unitNameEn);
        Set(unit, nameof(BranchProductUnitProjection.UnitKind), (byte)1);
        Set(unit, nameof(BranchProductUnitProjection.IsInventoryBaseUnit), isInventoryBaseUnit);
        Set(unit, nameof(BranchProductUnitProjection.IsSellable), true);
        Set(unit, nameof(BranchProductUnitProjection.IsOpenPackAllowed), false);
        Set(unit, nameof(BranchProductUnitProjection.IsWeightBased), false);
        Set(unit, nameof(BranchProductUnitProjection.QuantityPrecision), (byte)0);
        Set(unit, nameof(BranchProductUnitProjection.IsActive), true);
        return unit;
    }

    private static T New<T>() where T : class => (T)Activator.CreateInstance(typeof(T), nonPublic: true)!;

    private static void Set(object entity, string propertyName, object? value) =>
        entity.GetType().GetProperty(propertyName)!.SetValue(entity, value);

    private static void SetAudit(BranchDbContext context, object entity, DateTime now)
    {
        var entry = context.Entry(entity);
        if (entry.Metadata.FindProperty("CreatedAtUtc") is not null)
            entry.Property("CreatedAtUtc").CurrentValue = now;
        if (entry.Metadata.FindProperty("CreatedByUserId") is not null)
            entry.Property("CreatedByUserId").CurrentValue = Guid.Empty;
    }

    private static async Task AssertSqlErrorAsync(int expectedNumber, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            var sqlException = FindSqlException(exception);
            Assert.True(
                sqlException is not null,
                $"Expected SQL Server error {expectedNumber}, got {exception.GetType().Name}: {exception.Message}");
            Assert.Equal(expectedNumber, sqlException!.Number);
            return;
        }

        throw new InvalidOperationException($"Expected SQL Server error {expectedNumber}, but no exception was thrown.");
    }

    private static SqlException? FindSqlException(Exception exception) =>
        exception switch
        {
            SqlException sqlException => sqlException,
            { InnerException: { } innerException } => FindSqlException(innerException),
            _ => null
        };

    /// <summary>
    /// يحمل العناصر المحلية التي يستهدفها العزل والحجز في قاعدة الفرع المختبرة.
    /// </summary>
    private sealed record Seed(
        Warehouse Warehouse,
        WarehouseLocation Location,
        InventoryBatch Batch,
        Guid ProductId,
        Guid BaseUnitId,
        Guid RequestedUnitId);

    /// <summary>
    /// يوفّر لحظة UTC ثابتة لبناء علاقات الفروع المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
