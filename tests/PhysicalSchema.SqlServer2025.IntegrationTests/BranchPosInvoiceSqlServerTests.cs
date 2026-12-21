using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.Pos.Payments;
using Branch.Domain.Pos.Sales;
using Branch.Domain.Pos.Shifts;
using Branch.Infrastructure.Payments.PaymentMethods.Persistence;
using Branch.Infrastructure.Persistence;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود فواتير POS وبنودها وخصوماتها ومخصصاتها وسجلات الطباعة والإلغاء.
/// </summary>
public sealed class BranchPosInvoiceSqlServerTests
{
    private static readonly string[] Tables =
    [
        "sales.InvoiceSequences",
        "sales.SalesInvoices",
        "sales.SalesInvoiceLines",
        "sales.SalesInvoiceLineAttributeSnapshots",
        "sales.SalesInvoiceDiscounts",
        "sales.SalesInvoiceDiscountLineAllocations",
        "sales.SalesInvoiceBatchIssues",
        "sales.CompositeSaleComponentIssues",
        "sales.SalePaymentAllocations",
        "sales.InvoicePrintRecords",
        "sales.InvoiceCancellationRequests"
    ];

    private static readonly Dictionary<string, string> PrimaryKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sales.InvoiceSequences"] = "PK_InvoiceSequences",
        ["sales.SalesInvoices"] = "PK_SalesInvoices",
        ["sales.SalesInvoiceLines"] = "PK_SalesInvoiceLines",
        ["sales.SalesInvoiceLineAttributeSnapshots"] = "PK_SalesInvoiceLineAttributeSnapshots",
        ["sales.SalesInvoiceDiscounts"] = "PK_SalesInvoiceDiscounts",
        ["sales.SalesInvoiceDiscountLineAllocations"] = "PK_SalesInvoiceDiscountLineAllocations",
        ["sales.SalesInvoiceBatchIssues"] = "PK_SalesInvoiceBatchIssues",
        ["sales.CompositeSaleComponentIssues"] = "PK_CompositeSaleComponentIssues",
        ["sales.SalePaymentAllocations"] = "PK_SalePaymentAllocations",
        ["sales.InvoicePrintRecords"] = "PK_InvoicePrintRecords",
        ["sales.InvoiceCancellationRequests"] = "PK_InvoiceCancellationRequests"
    };

    private static readonly string[] ApprovedChecks =
    [
        "CK_SalesInvoices_InvoiceStatus_Code",
        "CK_SalesInvoiceLines_Quantity_Positive",
        "CK_SalesInvoiceLines_BaseQuantity_Positive",
        "CK_SalesInvoiceLines_ConversionFactorSnapshot_Positive",
        "CK_SalesInvoiceLines_MonetaryAmounts_NonNegative",
        "CK_SalesInvoiceLines_DiscountAmount_NotAboveGross",
        "CK_SalesInvoiceLines_NetAmount_MatchesGrossLessDiscount",
        "CK_SalesInvoiceLines_WeightSource_Code",
        "CK_SalesInvoiceLines_ManualWeightActor_Consistency",
        "CK_SalesInvoiceLineAttributeSnapshots_ValueType_Code",
        "CK_SalesInvoiceLineAttributeSnapshots_DisplayOrder_NonNegative",
        "CK_SalesInvoiceLineAttributeSnapshots_ValueGroup_MatchesType",
        "CK_SalesInvoiceDiscounts_DiscountSourceType_Code",
        "CK_SalesInvoiceDiscountLineAllocations_AllocationBasisAmount_Positive",
        "CK_SalesInvoiceDiscountLineAllocations_AllocatedAmount_NonNegative",
        "CK_SalePaymentAllocations_AllocationStatus_Code",
        "CK_InvoicePrintRecords_PrintType_Code",
        "CK_InvoiceCancellationRequests_RequestStatus_Code"
    ];

    private static readonly string[] UniqueIndexes =
    [
        "UX_InvoiceSequences_SequenceYear",
        "UX_SalesInvoices_InvoiceNumber",
        "UX_SalesInvoices_SequenceYear_SequenceNumber",
        "UX_SalesInvoices_OperationId",
        "UX_SalesInvoiceLines_Invoice_LineNumber",
        "UX_SalesInvoiceLineAttributeSnapshots_Line_AttributeCode",
        "UX_SalesInvoiceDiscountLineAllocations_Discount_Line"
    ];

    private static readonly string[] AlternateKeys =
    [
        "AK_SalesInvoiceLines_Line_Product_Unit",
        "AK_SalesInvoiceLines_Line_Invoice",
        "AK_SalesInvoiceDiscounts_Discount_Invoice",
        "AK_SalesInvoiceBatchIssues_Issue_Line"
    ];

    private static readonly string[] ForeignKeyPairs =
    [
        "sales.SalesInvoices>sales.CashierShifts",
        "sales.SalesInvoiceLines>sales.SalesInvoices",
        "sales.SalesInvoiceLines>catalog.ProductUnits",
        "sales.SalesInvoiceLineAttributeSnapshots>sales.SalesInvoiceLines",
        "sales.SalesInvoiceDiscounts>sales.SalesInvoices",
        "sales.SalesInvoiceDiscounts>sales.SalesInvoiceLines",
        "sales.SalesInvoiceDiscountLineAllocations>sales.SalesInvoiceDiscounts",
        "sales.SalesInvoiceDiscountLineAllocations>sales.SalesInvoiceLines",
        "sales.SalesInvoiceBatchIssues>sales.SalesInvoiceLines",
        "sales.SalesInvoiceBatchIssues>inventory.InventoryBatches",
        "sales.CompositeSaleComponentIssues>sales.SalesInvoiceLines",
        "sales.CompositeSaleComponentIssues>inventory.InventoryBatches",
        "sales.SalePaymentAllocations>sales.SalesInvoices",
        "sales.SalePaymentAllocations>payments.PaymentTransactions",
        "sales.SalePaymentAllocations>payments.PaymentMethods",
        "sales.InvoicePrintRecords>sales.SalesInvoices",
        "sales.InvoiceCancellationRequests>sales.SalesInvoices"
    ];

    [Fact]
    public async Task Approved_Columns_Keys_Checks_Indexes_And_Foreign_Keys_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPosInvoiceContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 9, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        foreach (var table in Tables)
            Assert.Equal(PrimaryKeys[table], await ReadPrimaryKeyNameAsync(database, table));

        var approved = ReadApprovedTableColumns();
        foreach (var table in Tables)
        {
            var columns = await ReadColumnsAsync(database, table);
            var expected = approved[table];
            Assert.Equal(expected.Count, columns.Count);
            foreach (var column in columns)
            {
                var name = (string)column["Name"]!;
                Assert.True(expected.TryGetValue(name, out var definition), $"Unexpected column {table}.{name}");
                Assert.Equal(definition.Type, FormatSqlType(column));
                Assert.Equal(definition.Nullable, (bool)column["IsNullable"]!);
            }
        }

        var tableList = string.Join(", ", Tables.Select(t => $"OBJECT_ID('{t}')"));
        var checks = await database.QueryAsync(
            $"SELECT name AS Name FROM sys.check_constraints WHERE parent_object_id IN ({tableList})");
        Assert.Equal(ApprovedChecks.Order(), checks.Select(x => (string)x["Name"]!).Order());

        var indexes = await database.QueryAsync(
            "SELECT i.name AS Name FROM sys.indexes AS i " +
            $"WHERE i.object_id IN ({tableList}) AND i.is_unique = 1 AND i.is_primary_key = 0 AND i.is_unique_constraint = 0");
        Assert.Equal(UniqueIndexes.Order(), indexes.Select(x => (string)x["Name"]!).Order());

        var alternateKeys = await database.QueryAsync(
            "SELECT kc.name AS Name FROM sys.key_constraints AS kc " +
            $"WHERE kc.parent_object_id IN ({tableList}) AND kc.type = 'UQ'");
        Assert.Equal(AlternateKeys.Order(), alternateKeys.Select(x => (string)x["Name"]!).Order());

        var foreignKeys = await database.QueryAsync(
            "SELECT OBJECT_SCHEMA_NAME(fk.parent_object_id) + '.' + OBJECT_NAME(fk.parent_object_id) AS Dependent, " +
            "OBJECT_SCHEMA_NAME(fk.referenced_object_id) + '.' + OBJECT_NAME(fk.referenced_object_id) AS Principal, " +
            "fk.delete_referential_action_desc AS [Action] FROM sys.foreign_keys AS fk " +
            $"WHERE fk.parent_object_id IN ({tableList})");
        Assert.Equal(ForeignKeyPairs.Order(), foreignKeys
            .Select(x => $"{(string)x["Dependent"]!}>{(string)x["Principal"]!}").Order());
        Assert.All(foreignKeys, fk => Assert.Equal("NO_ACTION", (string)fk["Action"]!));
    }

    [Fact]
    public async Task Invoice_Should_Roundtrip_And_Enforce_Approved_Constraints()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPosInvoiceModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var seed = await SeedAsync(context, clock);
        var cashierEmployeeId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var createdAt = clock.UtcNow.UtcDateTime;
        var shift = CashierShift.Open(
            cashierEmployeeId,
            deviceId,
            createdAt,
            openingCashAmount: 100m,
            createdOperationId: Guid.NewGuid());
        context.Set<CashierShift>().Add(shift);
        await context.SaveChangesAsync();

        var invoice = SalesInvoice.CreateDraft(shift.Id, cashierEmployeeId, deviceId, customerId, createdAt, Guid.NewGuid());
        invoice.AddLine(seed.ProductId, seed.ProductUnitId, "SKU-PHASE9", "منتج اختبار", "Test product",
            "وحدة الأساس", "Base unit", "BASE", quantity: 3m, baseQuantity: 3m, conversionFactorSnapshot: 1m,
            unitPrice: 5m, grossLineAmount: 15m, discountAmount: 2m);
        invoice.AddLine(seed.ProductId, seed.ProductUnitId, "SKU-PHASE9", "منتج اختبار", "Test product",
            "وحدة الأساس", "Base unit", "BASE", quantity: 2m, baseQuantity: 2m, conversionFactorSnapshot: 1m,
            unitPrice: 10m, grossLineAmount: 20m, discountAmount: 0m);
        var lines = invoice.Lines.OrderBy(x => x.LineNumber).ToList();
        var line1 = lines[0];
        var line2 = lines[1];
        invoice.AddLineDiscount(line1.Id, DiscountSourceType.ProductPromotion, Guid.NewGuid(), 1, "Line promo",
            2m, createdAt.AddSeconds(10));
        invoice.AddBasketDiscount(DiscountSourceType.BasketPromotion, Guid.NewGuid(), 1, "Basket promo",
            2m, createdAt.AddSeconds(20), [line1.Id, line2.Id]);

        var branchId = Guid.NewGuid();
        var paymentMethodId = Guid.NewGuid();
        var paymentMethod = New<BranchPaymentMethodProjection>();
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.PaymentMethodId), paymentMethodId);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.PaymentMethodCode), "CASH");
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.Name), "Cash");
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.MethodType), (byte)1);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.IntegrationMode), (byte)1);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.IsAllowedOffline), true);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.IsActive), true);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.CreatedAtUtc), createdAt);
        var payment = PaymentTransaction.InitiatePos(branchId, shift.Id, deviceId, paymentMethodId, invoice.Id,
            31m, "JOD", Guid.NewGuid(), createdAt.AddSeconds(30));
        payment.ConfirmByCashier(cashierEmployeeId, createdAt.AddSeconds(40));
        invoice.AddConfirmedPaymentAllocation(payment, 31m, createdAt.AddSeconds(50), Guid.NewGuid());

        var completedAt = createdAt.AddMinutes(1);
        var snapshots = new Dictionary<Guid, IReadOnlyCollection<SalesInvoiceLineAttributeSnapshotInput>>
        {
            [line1.Id] =
            [
                new SalesInvoiceLineAttributeSnapshotInput("SIZE", "الحجم", "Size",
                    SalesInvoiceAttributeValueType.Number, null, null, 500m, null, null, 0)
            ],
            [line2.Id] = []
        };
        invoice.CompleteWithAttributeSnapshots("BR01-2026-000001", 2026, 1, completedAt, snapshots);
        invoice.RecordBatchIssue(line1.Id, seed.BatchId, 3m, 2.5m);
        invoice.RecordCompositeComponentIssue(line1.Id, seed.ProductId, seed.ProductUnitId, seed.BatchId, 1m, 2.5m);
        invoice.RecordPrint(cashierEmployeeId, completedAt.AddSeconds(5), InvoicePrintType.Original, deviceId);

        var sequence = InvoiceSequence.Create(2026, createdAt);
        Assert.Equal(1, sequence.Allocate(completedAt));
        var cancellationRequest = InvoiceCancellationRequest.Submit(
            invoice, cashierEmployeeId, completedAt.AddMinutes(1), "Customer request");

        context.Set<BranchPaymentMethodProjection>().Add(paymentMethod);
        context.Set<SalesInvoice>().Add(invoice);
        var paymentEntry = context.Set<PaymentTransaction>().Add(payment);
        paymentEntry.Property("PersistedBranchId").CurrentValue = branchId;
        paymentEntry.Property("SourceBranchId").CurrentValue = branchId;
        paymentEntry.Property("SourceRecordId").CurrentValue = payment.Id;
        foreach (var allocation in invoice.DiscountLineAllocations)
            context.Set<SalesInvoiceDiscountLineAllocation>().Add(allocation);
        foreach (var batchIssue in invoice.BatchIssues)
            context.Set<SalesInvoiceBatchIssue>().Add(batchIssue);
        foreach (var componentIssue in invoice.ComponentIssues)
            context.Set<CompositeSaleComponentIssue>().Add(componentIssue);
        foreach (var line in invoice.Lines)
            foreach (var snapshot in line.GetAttributeSnapshots())
            {
                var entry = context.Set<SalesInvoiceLineAttributeSnapshot>().Add(snapshot);
                entry.Property("SalesInvoiceLineId").CurrentValue = line.Id;
            }
        context.Set<InvoiceSequence>().Add(sequence);
        context.Set<InvoiceCancellationRequest>().Add(cancellationRequest);
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        var stored = await context.Set<SalesInvoice>()
            .Include(x => x.Lines)
            .Include(x => x.Discounts)
            .Include(x => x.PaymentAllocations)
            .Include(x => x.PrintRecords)
            .SingleAsync(x => x.Id == invoice.Id);
        Assert.Equal(SalesInvoiceStatus.Completed, stored.Status);
        Assert.Equal("BR01-2026-000001", stored.InvoiceNumber);
        Assert.Equal("JOD", stored.CurrencyCode);
        Assert.Equal(31m, stored.FinalAmount);
        Assert.Equal(2, stored.Lines.Count);
        Assert.Equal(2, stored.Discounts.Count);
        Assert.Equal(2m, stored.Discounts.Where(x => x.SalesInvoiceLineId is null).Sum(x => x.DiscountAmount));
        var paymentAllocation = Assert.Single(stored.PaymentAllocations);
        Assert.Equal(31m, paymentAllocation.AllocatedAmount);
        Assert.Equal(paymentMethodId, paymentAllocation.PaymentMethodId);
        Assert.Equal(SalePaymentAllocationStatus.Confirmed, paymentAllocation.Status);
        var storedPayment = await context.Set<PaymentTransaction>().SingleAsync(x => x.Id == payment.Id);
        Assert.Equal(PaymentTransactionStatus.Confirmed, storedPayment.TransactionStatus);
        Assert.Equal(31m, storedPayment.Amount);
        var printRecord = Assert.Single(stored.PrintRecords);
        Assert.Equal(InvoicePrintType.Original, printRecord.Type);
        Assert.Equal(1, printRecord.CopySequence);

        var allocationRows = await context.Set<SalesInvoiceDiscountLineAllocation>()
            .Where(x => x.SalesInvoiceId == stored.Id)
            .ToListAsync();
        Assert.Equal(2, allocationRows.Count);
        Assert.Equal(2m, allocationRows.Sum(x => x.AllocatedAmount));

        var snapshotRow = Assert.Single(await context.Set<SalesInvoiceLineAttributeSnapshot>().ToListAsync());
        Assert.Equal("SIZE", snapshotRow.AttributeCode);
        Assert.Equal(500m, snapshotRow.NumberValue);
        Assert.Equal(SalesInvoiceAttributeValueType.Number, snapshotRow.ValueType);
        Assert.Single(await context.Set<SalesInvoiceBatchIssue>().Where(x => x.SalesInvoiceLineId == line1.Id).ToListAsync());
        Assert.Single(await context.Set<CompositeSaleComponentIssue>().Where(x => x.SalesInvoiceLineId == line1.Id).ToListAsync());

        var storedSequence = await context.Set<InvoiceSequence>().SingleAsync(x => x.SequenceYear == 2026);
        Assert.Equal(1, storedSequence.LastIssuedNumber);
        var storedRequest = await context.Set<InvoiceCancellationRequest>().SingleAsync(x => x.SalesInvoiceId == stored.Id);
        Assert.Equal(InvoiceCancellationRequestStatus.Submitted, storedRequest.Status);
        Assert.Equal("Customer request", storedRequest.Reason);

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.SalesInvoices SET InvoiceStatus = 9 WHERE SalesInvoiceId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.SalesInvoiceLines SET Quantity = 0 WHERE SalesInvoiceLineId = '{line1.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.SalesInvoiceLines SET WeightSource = 2, ManualWeightEnteredByEmployeeId = NULL " +
            $"WHERE SalesInvoiceLineId = '{line1.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.SalesInvoiceLines SET NetLineAmount = NetLineAmount + 1 WHERE SalesInvoiceLineId = '{line1.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.SalesInvoiceLineAttributeSnapshots SET ValueType = 1 WHERE SalesInvoiceLineId = '{line1.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.SalesInvoiceDiscounts SET DiscountSourceType = 9 WHERE SalesInvoiceId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.SalesInvoiceDiscountLineAllocations SET AllocationBasisAmount = 0 " +
            $"WHERE SalesInvoiceId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.SalePaymentAllocations SET AllocationStatus = 9 WHERE SalesInvoiceId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.InvoicePrintRecords SET PrintType = 9 WHERE SalesInvoiceId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.InvoiceCancellationRequests SET RequestStatus = 9 WHERE SalesInvoiceId = '{stored.Id}'"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO sales.SalesInvoices (SalesInvoiceId, InvoiceNumber, SequenceYear, SequenceNumber, CashierShiftId, " +
            "CashierEmployeeId, POSDeviceId, CustomerId, InvoiceStatus, CurrencyCode, SubtotalAmount, DiscountAmount, " +
            "FinalAmount, CreatedAtUtc, CompletedAtUtc, CancelledAtUtc, CancelledByEmployeeId, CancellationReason, OperationId) " +
            "SELECT NEWID(), InvoiceNumber, SequenceYear, SequenceNumber + 1, CashierShiftId, CashierEmployeeId, POSDeviceId, " +
            "CustomerId, InvoiceStatus, CurrencyCode, SubtotalAmount, DiscountAmount, FinalAmount, CreatedAtUtc, CompletedAtUtc, " +
            $"CancelledAtUtc, CancelledByEmployeeId, CancellationReason, NEWID() FROM sales.SalesInvoices WHERE SalesInvoiceId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM sales.SalesInvoices WHERE SalesInvoiceId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM catalog.ProductUnits WHERE ProductUnitId = '{seed.ProductUnitId}'"));
    }

    private static Dictionary<string, Dictionary<string, (string Type, bool Nullable)>> ReadApprovedTableColumns()
    {
        var result = new Dictionary<string, Dictionary<string, (string Type, bool Nullable)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in Tables)
            result[table] = new Dictionary<string, (string Type, bool Nullable)>(StringComparer.OrdinalIgnoreCase);
        var repositoryRoot = FindRepositoryRoot();
        using var csv = new TextFieldParser(Path.Combine(repositoryRoot, "docs", "technical-design",
            "approval-packages", "branch-column-source-register.csv"));
        csv.SetDelimiters(",");
        csv.HasFieldsEnclosedInQuotes = true;
        csv.ReadFields();
        while (!csv.EndOfData)
        {
            var row = csv.ReadFields()!;
            if (!result.TryGetValue(row[0], out var columns)) continue;
            var storeType = row[3].Split(" COLLATE ", StringSplitOptions.TrimEntries)[0];
            columns[row[2]] = (storeType, row[4].Equals("Yes", StringComparison.OrdinalIgnoreCase));
        }
        return result;
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln"))) return directory.FullName;
        throw new DirectoryNotFoundException("Repository root not found.");
    }

    private static async Task<Seed> SeedAsync(BranchDbContext context, FixedClock clock)
    {
        var now = clock.UtcNow.UtcDateTime;
        var category = New<BranchProductCategoryProjection>();
        Set(category, nameof(BranchProductCategoryProjection.ProductCategoryId), Guid.NewGuid());
        Set(category, nameof(BranchProductCategoryProjection.CategoryCode), "CAT-INVOICE");
        Set(category, nameof(BranchProductCategoryProjection.NameAr), "قسم فواتير نقطة البيع");
        Set(category, nameof(BranchProductCategoryProjection.NameEn), "POS invoice test category");
        Set(category, nameof(BranchProductCategoryProjection.IsActive), true);
        context.Set<BranchProductCategoryProjection>().Add(category);
        SetAudit(context, category, now);

        var productId = Guid.NewGuid();
        var product = New<BranchProductProjection>();
        Set(product, nameof(BranchProductProjection.ProductId), productId);
        Set(product, nameof(BranchProductProjection.SKU), "SKU-PHASE9");
        Set(product, nameof(BranchProductProjection.NameAr), "منتج اختبار");
        Set(product, nameof(BranchProductProjection.NameEn), "Test product");
        Set(product, nameof(BranchProductProjection.ProductCategoryId), category.ProductCategoryId);
        Set(product, nameof(BranchProductProjection.ProductStatus), (byte)1);
        Set(product, nameof(BranchProductProjection.RequiresExpiryTracking), false);
        context.Set<BranchProductProjection>().Add(product);
        SetAudit(context, product, now);

        var productUnitId = Guid.NewGuid();
        var unit = New<BranchProductUnitProjection>();
        Set(unit, nameof(BranchProductUnitProjection.ProductUnitId), productUnitId);
        Set(unit, nameof(BranchProductUnitProjection.ProductId), productId);
        Set(unit, nameof(BranchProductUnitProjection.UnitCode), "BASE");
        Set(unit, nameof(BranchProductUnitProjection.UnitNameAr), "وحدة الأساس");
        Set(unit, nameof(BranchProductUnitProjection.UnitNameEn), "Base unit");
        Set(unit, nameof(BranchProductUnitProjection.UnitKind), (byte)1);
        Set(unit, nameof(BranchProductUnitProjection.IsInventoryBaseUnit), true);
        Set(unit, nameof(BranchProductUnitProjection.IsSellable), true);
        Set(unit, nameof(BranchProductUnitProjection.IsOpenPackAllowed), false);
        Set(unit, nameof(BranchProductUnitProjection.IsWeightBased), false);
        Set(unit, nameof(BranchProductUnitProjection.QuantityPrecision), (byte)0);
        Set(unit, nameof(BranchProductUnitProjection.IsActive), true);
        context.Set<BranchProductUnitProjection>().Add(unit);
        SetAudit(context, unit, now);

        var warehouse = Warehouse.Create("PHASE9", "مستودع اختبار الفواتير");
        context.Warehouses.Add(warehouse);
        var batch = InventoryBatch.Create(productId, productUnitId, warehouse.Id, now, originalQuantity: 100m,
            unitCost: 2.5m, requiresExpiryTracking: false, batchCode: "BATCH-INVOICE");
        context.Set<InventoryBatch>().Add(batch);
        await context.SaveChangesAsync();
        return new Seed(productId, productUnitId, batch.Id);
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

    private static async Task<string> ReadPrimaryKeyNameAsync(SqlServer2025TestDatabase database, string table)
    {
        var rows = await database.QueryAsync(
            "SELECT kc.name AS Name FROM sys.key_constraints AS kc " +
            $"WHERE kc.parent_object_id = OBJECT_ID('{table}') AND kc.type = 'PK'");
        return (string)Assert.Single(rows)["Name"]!;
    }

    private static Task<IReadOnlyList<Dictionary<string, object?>>> ReadColumnsAsync(
        SqlServer2025TestDatabase database,
        string table) =>
        database.QueryAsync(
            "SELECT c.name AS Name, t.name AS TypeName, c.max_length AS MaxLength, c.precision AS [Precision], " +
            "c.scale AS Scale, c.is_nullable AS IsNullable " +
            "FROM sys.columns AS c JOIN sys.types AS t ON t.user_type_id = c.user_type_id " +
            $"WHERE c.object_id = OBJECT_ID('{table}')");

    private static string FormatSqlType(Dictionary<string, object?> column)
    {
        var typeName = (string)column["TypeName"]!;
        var maxLength = Convert.ToInt32(column["MaxLength"]);
        var precision = Convert.ToInt32(column["Precision"]);
        var scale = Convert.ToInt32(column["Scale"]);
        return typeName switch
        {
            "timestamp" => "rowversion",
            "nvarchar" => $"nvarchar({maxLength / 2})",
            "char" => $"char({maxLength})",
            "decimal" => $"decimal({precision},{scale})",
            "datetime2" => $"datetime2({scale})",
            _ => typeName
        };
    }

    private static BranchDbContext CreateContext(SqlServer2025TestDatabase database, FixedClock clock) =>
        new(new DbContextOptionsBuilder<BranchDbContext>()
            .UseSqlServer(database.ConnectionString)
            .Options, clock);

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
    /// يحمل معرفات الكتالوج والدفعة التي تعتمد عليها فاتورة الاختبار.
    /// </summary>
    private sealed record Seed(Guid ProductId, Guid ProductUnitId, Guid BatchId);

    /// <summary>
    /// يوفّر لحظة UTC ثابتة لبناء دورة حياة الفاتورة المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
