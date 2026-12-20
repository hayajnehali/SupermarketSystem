using Branch.Domain.Inventory.Stocktakes;
using Branch.Infrastructure.Persistence;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود قفل الجرد المحلي المعتمدة في TD-18 §7.5 وTD-32E.
/// </summary>
public sealed class BranchStocktakeLockSqlServerTests
{
    private static readonly Dictionary<string, (string Type, bool Nullable)> ApprovedColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["StocktakeLockId"] = ("uniqueidentifier", false),
        ["StocktakeId"] = ("uniqueidentifier", false),
        ["StocktakeScopeLineId"] = ("uniqueidentifier", false),
        ["ProductId"] = ("uniqueidentifier", false),
        ["WarehouseLocationId"] = ("uniqueidentifier", true),
        ["LockedAtUtc"] = ("datetime2", false),
        ["ReleasedAtUtc"] = ("datetime2", true),
        ["RowVersion"] = ("timestamp", false)
    };

    [Fact]
    public async Task Approved_Columns_Primary_Key_And_Local_Product_Foreign_Key_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchStocktakeLockContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var columns = await database.QueryAsync(
            "SELECT c.name AS Name, t.name AS TypeName, c.is_nullable AS IsNullable " +
            "FROM sys.columns AS c JOIN sys.types AS t ON t.user_type_id = c.user_type_id " +
            "WHERE c.object_id = OBJECT_ID('inventory.StocktakeLocks')");
        Assert.Equal(ApprovedColumns.Count, columns.Count);
        foreach (var column in columns)
        {
            Assert.True(
                ApprovedColumns.TryGetValue((string)column["Name"]!, out var approved),
                $"Unexpected column inventory.StocktakeLocks.{column["Name"]}");
            Assert.Equal(approved.Type, (string)column["TypeName"]!);
            Assert.Equal(approved.Nullable, (bool)column["IsNullable"]!);
        }

        var primaryKey = await database.QueryAsync(
            "SELECT kc.name AS Name FROM sys.key_constraints AS kc " +
            "WHERE kc.parent_object_id = OBJECT_ID('inventory.StocktakeLocks') AND kc.type = 'PK'");
        Assert.Equal("PK_StocktakeLocks", (string)Assert.Single(primaryKey)["Name"]!);

        var foreignKeys = await database.QueryAsync(
            "SELECT fk.name AS Name, rt.name AS ReferencedTable, fk.delete_referential_action_desc AS [Action] " +
            "FROM sys.foreign_keys AS fk JOIN sys.tables AS rt ON rt.object_id = fk.referenced_object_id " +
            "WHERE fk.parent_object_id = OBJECT_ID('inventory.StocktakeLocks')");
        var foreignKey = Assert.Single(foreignKeys);
        Assert.Equal("FK_StocktakeLocks_Products_ProductId", (string)foreignKey["Name"]!);
        Assert.Equal("Products", (string)foreignKey["ReferencedTable"]!);
        Assert.Equal("NO_ACTION", (string)foreignKey["Action"]!);

        // يبقى معرّفا الجرد والنطاق ارتباطين مركزيين بلا علاقات محلية، والقيود غير معتمدة على هذا الجدول.
        Assert.Empty(await database.QueryAsync(
            "SELECT name AS Name FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID('inventory.StocktakeLocks')"));
        Assert.Empty(await database.QueryAsync(
            "SELECT name AS Name FROM sys.indexes WHERE object_id = OBJECT_ID('inventory.StocktakeLocks') " +
            "AND is_unique = 1 AND index_id <> 1"));
    }

    [Fact]
    public async Task Stocktake_Lock_Should_Roundtrip_And_Respect_The_Local_Product_Foreign_Key()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchStocktakeLockModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var productId = await SeedProductAsync(context, clock);
        var lockedAt = clock.UtcNow.UtcDateTime;

        var stocktakeLock = StocktakeLock.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            productId,
            lockedAt,
            warehouseLocationId: Guid.NewGuid());
        context.Set<StocktakeLock>().Add(stocktakeLock);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var stored = await context.Set<StocktakeLock>().SingleAsync(x => x.Id == stocktakeLock.Id);
        Assert.Equal(productId, stored.ProductId);
        Assert.Equal(lockedAt, stored.LockedAtUtc);
        Assert.Null(stored.ReleasedAtUtc);
        Assert.True(stored.IsActive);

        var firstVersion = await ReadRowVersionAsync(database, stored.Id);
        stored.Release(lockedAt.AddMinutes(30));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var released = await context.Set<StocktakeLock>().SingleAsync(x => x.Id == stored.Id);
        Assert.Equal(lockedAt.AddMinutes(30), released.ReleasedAtUtc);
        Assert.False(released.IsActive);
        Assert.NotEqual(firstVersion, await ReadRowVersionAsync(database, released.Id));

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "INSERT INTO inventory.StocktakeLocks (StocktakeLockId, StocktakeId, StocktakeScopeLineId, ProductId, LockedAtUtc) " +
            $"VALUES ('{Guid.NewGuid()}', '{Guid.NewGuid()}', '{Guid.NewGuid()}', '{Guid.NewGuid()}', '{lockedAt:o}')"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM catalog.Products WHERE ProductId = '{productId}'"));
    }

    private static BranchDbContext CreateContext(SqlServer2025TestDatabase database, FixedClock clock) =>
        new(new DbContextOptionsBuilder<BranchDbContext>()
            .UseSqlServer(database.ConnectionString)
            .Options, clock);

    /// <summary>
    /// يزرع منتج الكتالوج المحلي الذي يشير إليه قفل الجرد قبل اختبار العلاقة المحلية.
    /// </summary>
    private static async Task<Guid> SeedProductAsync(BranchDbContext context, FixedClock clock)
    {
        var now = clock.UtcNow.UtcDateTime;

        var category = New<BranchProductCategoryProjection>();
        Set(category, nameof(BranchProductCategoryProjection.ProductCategoryId), Guid.NewGuid());
        Set(category, nameof(BranchProductCategoryProjection.CategoryCode), "CAT-LOCK");
        Set(category, nameof(BranchProductCategoryProjection.NameAr), "قسم اختبار قفل الجرد");
        Set(category, nameof(BranchProductCategoryProjection.NameEn), "Stocktake lock test category");
        Set(category, nameof(BranchProductCategoryProjection.IsActive), true);
        context.Set<BranchProductCategoryProjection>().Add(category);
        SetAudit(context, category, now);

        var product = New<BranchProductProjection>();
        Set(product, nameof(BranchProductProjection.ProductId), Guid.NewGuid());
        Set(product, nameof(BranchProductProjection.SKU), "SKU-LOCK");
        Set(product, nameof(BranchProductProjection.NameAr), "منتج اختبار قفل الجرد");
        Set(product, nameof(BranchProductProjection.NameEn), "Stocktake lock test product");
        Set(product, nameof(BranchProductProjection.ProductCategoryId), category.ProductCategoryId);
        Set(product, nameof(BranchProductProjection.ProductStatus), (byte)1);
        Set(product, nameof(BranchProductProjection.RequiresExpiryTracking), false);
        context.Set<BranchProductProjection>().Add(product);
        SetAudit(context, product, now);

        await context.SaveChangesAsync();
        return product.ProductId;
    }

    private static async Task<byte[]> ReadRowVersionAsync(SqlServer2025TestDatabase database, Guid lockId)
    {
        var row = Assert.Single(await database.QueryAsync(
            "SELECT RowVersion AS RowVersion FROM inventory.StocktakeLocks " +
            $"WHERE StocktakeLockId = '{lockId}'"));
        return (byte[])row["RowVersion"]!;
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
    /// يوفّر لحظة UTC ثابتة لبناء علاقات الفرع المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
