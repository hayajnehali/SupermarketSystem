using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 للمفاتيح البديلة والفهارس الفريدة والمفاتيح الخارجية المخصّصة لنطاق
/// Online/Fulfillment وCRM/Loyalty (F-48-01/F-48-02 وF-49-01…F-49-04): ثمانية قيود فريدة وفهرس فريد
/// مُفلتر، وثمانية عشر علاقة NO ACTION مفعّلة وموثوقة، مع إثباتات موجبة وسالبة لصفحة tuples في كل
/// علاقة. عقود DDL معزولة فقط؛ لا يُش منها migration ولا تمثّل اعتماد مخطط إنتاجي (قاعدة الخارطة 6).
/// </summary>
public sealed class FulfillmentCrmKeyFkContractTests
{
    /// <summary>
    /// كتالوج sys.indexes: عقد DDL يعرّف بالضبط ثمانية قيود فريدة على المفاتيح البديلة المعتمدة
    /// وفهرسًا فريدًا مُفلترًا واحدًا لتعيين الشكوى النشط، بالأعمدة وتعريف التصفية المحدّدة.
    /// </summary>
    [Fact]
    public async Task Contract_Ddl_Declares_The_Eight_Alternate_Keys_And_The_Filtered_Active_Assignment_Index()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmUniqueCatalog");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);

        var rows = await database.QueryAsync("""
            SELECT SCHEMA_NAME(tableRow.schema_id) AS SchemaName,
                   tableRow.name AS TableName,
                   uniqueIndex.name AS IndexName,
                   uniqueIndex.has_filter AS HasFilter,
                   ISNULL(uniqueIndex.filter_definition, '') AS FilterDefinition,
                   (SELECT STRING_AGG(indexColumn.name, ',')
                           WITHIN GROUP (ORDER BY keyEntry.key_ordinal)
                      FROM sys.index_columns AS keyEntry
                      INNER JOIN sys.columns AS indexColumn
                          ON indexColumn.object_id = keyEntry.object_id
                         AND indexColumn.column_id = keyEntry.column_id
                     WHERE keyEntry.object_id = uniqueIndex.object_id
                       AND keyEntry.index_id = uniqueIndex.index_id
                       AND keyEntry.is_included_column = 0) AS Columns
            FROM sys.indexes AS uniqueIndex
            INNER JOIN sys.tables AS tableRow ON tableRow.object_id = uniqueIndex.object_id
            WHERE uniqueIndex.is_unique = 1
              AND uniqueIndex.is_primary_key = 0
              AND uniqueIndex.type > 0
            ORDER BY uniqueIndex.name;
            """);

        var actual = rows
            .Select(row => (
                Table: (string)row["TableName"]!,
                Index: (string)row["IndexName"]!,
                Columns: (string)row["Columns"]!,
                HasFilter: Convert.ToBoolean(row["HasFilter"]),
                Filter: (string)row["FilterDefinition"]!))
            .OrderBy(entry => entry.Index, StringComparer.Ordinal)
            .ToArray();

        var expected = new[]
        {
            ("ComplaintAssignments", "UX_ComplaintAssignments_ComplaintAssignmentId_CustomerComplaintId",
             "ComplaintAssignmentId,CustomerComplaintId", false, ""),
            ("ComplaintAssignments", "UX_ComplaintAssignments_CustomerComplaintId",
             "CustomerComplaintId", true, "UnassignedAtUtc IS NULL"),
            ("DeliveryAreas", "UX_DeliveryAreas_DeliveryAreaId_DeliveryCityId",
             "DeliveryAreaId,DeliveryCityId", false, ""),
            ("FulfillmentTasks", "UX_FulfillmentTasks_OrderId_TaskType", "OrderId,TaskType", false, ""),
            ("LoyaltyPointLotAllocations",
             "UX_LoyaltyPointLotAllocations_LoyaltyPointTransactionId_LoyaltyPointLotId_AllocationType",
             "LoyaltyPointTransactionId,LoyaltyPointLotId,AllocationType", false, ""),
            ("LoyaltyPointLots", "UX_LoyaltyPointLots_LoyaltyPointLotId_LoyaltyAccountId",
             "LoyaltyPointLotId,LoyaltyAccountId", false, ""),
            ("LoyaltyPointTransactions",
             "UX_LoyaltyPointTransactions_LoyaltyPointTransactionId_LoyaltyAccountId",
             "LoyaltyPointTransactionId,LoyaltyAccountId", false, ""),
            ("Orders", "UX_Orders_OrderId_BranchId", "OrderId,BranchId", false, ""),
            ("Orders", "UX_Orders_OrderId_CustomerId", "OrderId,CustomerId", false, ""),
        }
        .OrderBy(entry => entry.Item2, StringComparer.Ordinal)
        .Select(entry => (Table: entry.Item1, Index: entry.Item2, Columns: entry.Item3, HasFilter: entry.Item4, Filter: entry.Item5))
        .ToArray();

        Assert.Equal(expected.Length, actual.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            Assert.Equal(expected[index].Table, actual[index].Table);
            Assert.Equal(expected[index].Index, actual[index].Index);
            Assert.Equal(expected[index].Columns, actual[index].Columns);
            Assert.Equal(expected[index].HasFilter, actual[index].HasFilter);
            if (expected[index].HasFilter)
            {
                // SQL Server يخزّن أسماء الأعمدة بين قوسين مربّعين في filter_definition؛ تُزال للتقييس.
                var normalizedFilter = actual[index].Filter
                    .Replace("[", string.Empty, StringComparison.Ordinal)
                    .Replace("]", string.Empty, StringComparison.Ordinal);
                Assert.Contains(expected[index].Filter, normalizedFilter, StringComparison.Ordinal);
            }
            else
            {
                Assert.Equal(string.Empty, actual[index].Filter);
            }
        }
    }

    /// <summary>
    /// كتالوج sys.foreign_keys: عقد DDL يسرد بالضبط ثمانية عشر علاقة مخصّصة لنتائج F-48-01/F-48-02
    /// وF-49-01…F-49-04 — ستة عشر Central واثنتان Branch — كلها NO ACTION ومفعّلة وموثوقة.
    /// </summary>
    [Fact]
    public async Task Contract_Ddl_Foreign_Key_Catalog_Has_Exactly_The_Eighteen_Finding_Scoped_Relationships()
    {
        var centralTuples = new[]
        {
            ("online", "OrderDeliveryDetails", "DeliveryAreaId,DeliveryCityId",
             "online", "DeliveryAreas", "DeliveryAreaId,DeliveryCityId"),
            ("fulfillment", "FulfillmentTasks", "OrderId,BranchId", "online", "Orders", "OrderId,BranchId"),
            ("online", "OrderNotifications", "OrderId,CustomerId", "online", "Orders", "OrderId,CustomerId"),
            ("fulfillment", "DeliveryDisputes", "OrderId,CustomerId", "online", "Orders", "OrderId,CustomerId"),
            ("crm", "LoyaltyPointTransactions", "LoyaltyAccountId", "crm", "LoyaltyAccounts", "LoyaltyAccountId"),
            ("crm", "LoyaltyPointLotAllocations", "LoyaltyAccountId", "crm", "LoyaltyAccounts", "LoyaltyAccountId"),
            ("crm", "LoyaltyPointLotAllocations", "LoyaltyPointLotId,LoyaltyAccountId",
             "crm", "LoyaltyPointLots", "LoyaltyPointLotId,LoyaltyAccountId"),
            ("crm", "LoyaltyPointLotAllocations", "LoyaltyPointTransactionId,LoyaltyAccountId",
             "crm", "LoyaltyPointTransactions", "LoyaltyPointTransactionId,LoyaltyAccountId"),
            ("crm", "CustomerComplaints", "RelatedOrderId,CustomerId", "online", "Orders", "OrderId,CustomerId"),
            ("crm", "ComplaintActions", "ComplaintAssignmentId,CustomerComplaintId",
             "crm", "ComplaintAssignments", "ComplaintAssignmentId,CustomerComplaintId"),
            ("crm", "LoyaltyProgramRules", "ApprovedByUserId", "auth", "Users", "UserId"),
            ("crm", "CustomerDuplicateResolutions", "DecidedByUserId", "auth", "Users", "UserId"),
            ("crm", "CustomerComplaints", "CreatedByUserId", "auth", "Users", "UserId"),
            ("crm", "ComplaintAssignments", "AssignedByUserId", "auth", "Users", "UserId"),
            ("crm", "ComplaintActions", "ActorUserId", "auth", "Users", "UserId"),
            ("crm", "ComplaintAssignments", "AssignedEmployeeId", "org", "Employees", "EmployeeId"),
        };

        var branchTuples = new[]
        {
            ("fulfillment", "DeliveryReturnInspections", "InventoryMovementId",
             "inventory", "InventoryMovements", "InventoryMovementId"),
            ("fulfillment", "DeliveryReturnInspections", "InventoryQuarantineId",
             "inventory", "InventoryQuarantines", "InventoryQuarantineId"),
        };

        await using var centralDatabase = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmCentralFkCatalog");
        Assert.StartsWith("17.", centralDatabase.ProductVersion);
        await centralDatabase.ExecuteAsync(FulfillmentCrmContractSchemas.Central);
        var centralFks = await LoadForeignKeysAsync(centralDatabase);

        Assert.Equal(
            centralTuples.OrderBy(SortKey, StringComparer.Ordinal).ToArray(),
            centralFks.Select(entry => entry.Tuple).OrderBy(SortKey, StringComparer.Ordinal).ToArray());
        AssertAllNoActionEnabledAndTrusted(centralFks);

        await using var branchDatabase = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmBranchFkCatalog");
        Assert.StartsWith("17.", branchDatabase.ProductVersion);
        await branchDatabase.ExecuteAsync(FulfillmentCrmContractSchemas.Branch);
        var branchFks = await LoadForeignKeysAsync(branchDatabase);

        Assert.Equal(
            branchTuples.OrderBy(SortKey, StringComparer.Ordinal).ToArray(),
            branchFks.Select(entry => entry.Tuple).OrderBy(SortKey, StringComparer.Ordinal).ToArray());
        AssertAllNoActionEnabledAndTrusted(branchFks);
    }

    /// <summary>
    /// F-48-02: مفتاح FulfillmentTasks المركّب (OrderId, BranchId) يقبل مهمة على الفرع الصحيح فقط،
    /// ويرفض الفرع الأجنبي، ويمنع حذف الطلب المرجعي، ويمنع تكرار نوع المهمة الواحد للطلب نفسه.
    /// </summary>
    [Fact]
    public async Task FulfillmentTask_Composite_Fk_Enforces_Order_Branch_Ownership_And_Task_Type_Unique()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmTaskOwnership");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);

        var orderId = "a1000000-0000-0000-0000-000000000001";
        var branchId = "a1000000-0000-0000-0000-000000000002";
        await database.ExecuteAsync($"""
            INSERT INTO online.Orders (OrderId, BranchId, CustomerId)
            VALUES ('{orderId}', '{branchId}', NEWID());
            """);

        // المهمة على الفرع المخصّص للطلب تُقبل.
        await database.ExecuteAsync($"""
            INSERT INTO fulfillment.FulfillmentTasks
                (FulfillmentTaskId, OrderId, BranchId, TaskType)
            VALUES ('a1000000-0000-0000-0000-000000000011', '{orderId}', '{branchId}', 1);
            """);

        // مهمة على فرع آخر لنفس الطلب تُرفض من المفتاح المركّب.
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO fulfillment.FulfillmentTasks
                (FulfillmentTaskId, OrderId, BranchId, TaskType)
            VALUES ('a1000000-0000-0000-0000-000000000012', '{orderId}', NEWID(), 2);
            """);

        // نوع مهمة ثانٍ مسموح، وتكرار النوع نفسه لنفس الطلب يُرفض من المفتاح الفريد.
        await database.ExecuteAsync($"""
            INSERT INTO fulfillment.FulfillmentTasks
                (FulfillmentTaskId, OrderId, BranchId, TaskType)
            VALUES ('a1000000-0000-0000-0000-000000000013', '{orderId}', '{branchId}', 2);
            """);
        await AssertUniqueViolationAsync(database, $"""
            INSERT INTO fulfillment.FulfillmentTasks
                (FulfillmentTaskId, OrderId, BranchId, TaskType)
            VALUES ('a1000000-0000-0000-0000-000000000014', '{orderId}', '{branchId}', 2);
            """);

        // حذف الطلب المرجعي محظور ما دامت توجد مهمة تشير إليه (NO ACTION).
        await AssertConstraintViolationAsync(database, $"""
            DELETE FROM online.Orders WHERE OrderId = '{orderId}';
            """);
    }

    /// <summary>
    /// F-48-02: مفتاحا (OrderId, CustomerId) في الإشعارات والنزاعات يقبلان عميل الطلب فقط ويرفضان
    /// عميلًا أجنبيًا لنفس الطلب.
    /// </summary>
    [Fact]
    public async Task OrderNotification_And_DeliveryDispute_Composite_Fks_Enforce_The_Order_Customer()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmOrderCustomer");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);

        var orderId = "b1000000-0000-0000-0000-000000000001";
        var customerId = "b1000000-0000-0000-0000-000000000002";
        await database.ExecuteAsync($"""
            INSERT INTO online.Orders (OrderId, BranchId, CustomerId)
            VALUES ('{orderId}', NEWID(), '{customerId}');
            """);

        await database.ExecuteAsync($"""
            INSERT INTO online.OrderNotifications (OrderNotificationId, OrderId, CustomerId)
            VALUES ('b1000000-0000-0000-0000-000000000011', '{orderId}', '{customerId}');

            INSERT INTO fulfillment.DeliveryDisputes (DeliveryDisputeId, OrderId, CustomerId)
            VALUES ('b1000000-0000-0000-0000-000000000012', '{orderId}', '{customerId}');
            """);

        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO online.OrderNotifications (OrderNotificationId, OrderId, CustomerId)
            VALUES ('b1000000-0000-0000-0000-000000000021', '{orderId}', NEWID());
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO fulfillment.DeliveryDisputes (DeliveryDisputeId, OrderId, CustomerId)
            VALUES ('b1000000-0000-0000-0000-000000000022', '{orderId}', NEWID());
            """);
    }

    /// <summary>
    /// F-48-02: مفتاح OrderDeliveryDetails المركّب (DeliveryAreaId, DeliveryCityId) يقبل زوج المدينة
    /// والمنطقة المطابق للمنطقة المعتمدة ويرفض منطقة من مدينة أخرى، ويقبل الزوج الفارغ لصف التوصيل
    /// غير المكتمل.
    /// </summary>
    [Fact]
    public async Task OrderDeliveryDetail_City_Area_Composite_Fk_Enforces_A_Belongs_To_Its_City()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmCityArea");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);

        var areaId = "c1000000-0000-0000-0000-000000000001";
        var cityId = "c1000000-0000-0000-0000-000000000002";
        await database.ExecuteAsync($"""
            INSERT INTO online.DeliveryAreas (DeliveryAreaId, DeliveryCityId)
            VALUES ('{areaId}', '{cityId}');

            INSERT INTO online.OrderDeliveryDetails
                (OrderDeliveryDetailId, OrderId, DeliveryAreaId, DeliveryCityId)
            VALUES ('c1000000-0000-0000-0000-000000000011', NEWID(), NULL, NULL);
            """);

        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO online.OrderDeliveryDetails
                (OrderDeliveryDetailId, OrderId, DeliveryAreaId, DeliveryCityId)
            VALUES ('c1000000-0000-0000-0000-000000000012', NEWID(), '{areaId}', NEWID());
            """);

        await database.ExecuteAsync($"""
            INSERT INTO online.OrderDeliveryDetails
                (OrderDeliveryDetailId, OrderId, DeliveryAreaId, DeliveryCityId)
            VALUES ('c1000000-0000-0000-0000-000000000013', NEWID(), '{areaId}', '{cityId}');
            """);
    }

    /// <summary>
    /// F-48-01: علاقتا الفحص الاختياريتان إلى حركات وإجراءات المخزون في Branch تقبلان القيمة الفارغة
    /// والوالد الصحيح، وترفضان والدًا مفقودًا ويمنعان حذف الوالد المرجعي.
    /// </summary>
    [Fact]
    public async Task DeliveryReturnInspection_Optional_Inventory_Fks_Accept_Null_And_Valid_Parents_Only()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmBranchInventory");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Branch);

        var movementId = "d1000000-0000-0000-0000-000000000001";
        var quarantineId = "d1000000-0000-0000-0000-000000000002";
        await database.ExecuteAsync($"""
            INSERT INTO inventory.InventoryMovements (InventoryMovementId) VALUES ('{movementId}');
            INSERT INTO inventory.InventoryQuarantines (InventoryQuarantineId) VALUES ('{quarantineId}');

            INSERT INTO fulfillment.DeliveryReturnInspections
                (DeliveryReturnInspectionId, FailedDeliveryReturnLineId, InventoryMovementId, InventoryQuarantineId)
            VALUES ('d1000000-0000-0000-0000-000000000011', NEWID(), NULL, NULL);

            INSERT INTO fulfillment.DeliveryReturnInspections
                (DeliveryReturnInspectionId, FailedDeliveryReturnLineId, InventoryMovementId, InventoryQuarantineId)
            VALUES ('d1000000-0000-0000-0000-000000000012', NEWID(), '{movementId}', '{quarantineId}');
            """);

        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO fulfillment.DeliveryReturnInspections
                (DeliveryReturnInspectionId, FailedDeliveryReturnLineId, InventoryMovementId, InventoryQuarantineId)
            VALUES ('d1000000-0000-0000-0000-000000000021', NEWID(), NEWID(), NULL);
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO fulfillment.DeliveryReturnInspections
                (DeliveryReturnInspectionId, FailedDeliveryReturnLineId, InventoryMovementId, InventoryQuarantineId)
            VALUES ('d1000000-0000-0000-0000-000000000022', NEWID(), NULL, NEWID());
            """);

        await AssertConstraintViolationAsync(database, $"""
            DELETE FROM inventory.InventoryMovements WHERE InventoryMovementId = '{movementId}';
            """);
    }

    /// <summary>
    /// F-49-01 وF-49-02: حساب الولاء إلزامي على قيد الدفعات، وعمود LoyaltyAccountId الإلزامي في
    /// التخصيصات، والمفتاحان المركّبان يمنعان تخصيصًا لحساب آخر غير حساب الدفعة والدفعة، مع بقاء
    /// المفتاح الفريد الثلاثي المحفوظ قيدًا فريدًا فعّالًا.
    /// </summary>
    [Fact]
    public async Task Loyalty_Account_Fk_And_Same_Account_Composite_Fks_Enforce_One_Loyalty_Account()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmLoyaltyOwnership");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);

        var accountOne = "e1000000-0000-0000-0000-000000000001";
        var accountTwo = "e1000000-0000-0000-0000-000000000002";
        var transactionId = "e1000000-0000-0000-0000-000000000003";
        var lotId = "e1000000-0000-0000-0000-000000000004";
        await database.ExecuteAsync($"""
            INSERT INTO crm.LoyaltyAccounts (LoyaltyAccountId) VALUES ('{accountOne}'), ('{accountTwo}');

            INSERT INTO crm.LoyaltyPointTransactions
                (LoyaltyPointTransactionId, LoyaltyAccountId, SourceType)
            VALUES ('{transactionId}', '{accountOne}', 1);

            INSERT INTO crm.LoyaltyPointLots
                (LoyaltyPointLotId, LoyaltyAccountId, EarnedPoints, RemainingPoints, EarnedAtUtc, ExpiresAtUtc)
            VALUES ('{lotId}', '{accountOne}', 100.000, 100.000, '2026-01-01T00:00:00', '2027-01-01T00:00:00');
            """);

        // F-49-01: قيد الدفعات إلى حساب غير موجود يُرفض.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.LoyaltyPointTransactions
                (LoyaltyPointTransactionId, LoyaltyAccountId, SourceType)
            VALUES ('e1000000-0000-0000-0000-000000000011', NEWID(), 1);
            """);

        // F-49-02: تخصيص مطابق للحساب يُقبل.
        await database.ExecuteAsync($"""
            INSERT INTO crm.LoyaltyPointLotAllocations
                (LoyaltyPointLotAllocationId, LoyaltyPointLotId, LoyaltyPointTransactionId, LoyaltyAccountId,
                 AllocatedPoints, AllocationType)
            VALUES ('e1000000-0000-0000-0000-000000000012', '{lotId}', '{transactionId}', '{accountOne}',
                    10.000, 1);
            """);

        // تخصيص بحساب مختلف عن حساب الدفعة والدفعة يُرفض من المفتاح المركّب.
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO crm.LoyaltyPointLotAllocations
                (LoyaltyPointLotAllocationId, LoyaltyPointLotId, LoyaltyPointTransactionId, LoyaltyAccountId,
                 AllocatedPoints, AllocationType)
            VALUES ('e1000000-0000-0000-0000-000000000013', '{lotId}', '{transactionId}', '{accountTwo}',
                    10.000, 2);
            """);

        // عمود LoyaltyAccountId إلزامي: الفراغ يُرفض بالخطأ 515 قبل أي CHECK أو FK.
        await AssertNotNullViolationAsync(database, $"""
            INSERT INTO crm.LoyaltyPointLotAllocations
                (LoyaltyPointLotAllocationId, LoyaltyPointLotId, LoyaltyPointTransactionId, LoyaltyAccountId,
                 AllocatedPoints, AllocationType)
            VALUES ('e1000000-0000-0000-0000-000000000014', '{lotId}', '{transactionId}', NULL, 10.000, 3);
            """);

        // المفتاح الثلاثي المحفوظ (الدفعة، الدفعة، نوع التخصيص) لا يقبل التكرار.
        await AssertUniqueViolationAsync(database, $"""
            INSERT INTO crm.LoyaltyPointLotAllocations
                (LoyaltyPointLotAllocationId, LoyaltyPointLotId, LoyaltyPointTransactionId, LoyaltyAccountId,
                 AllocatedPoints, AllocationType)
            VALUES ('e1000000-0000-0000-0000-000000000015', '{lotId}', '{transactionId}', '{accountOne}',
                    5.000, 1);
            """);

        // حذف الحساب المرجعي محظور ما دام هناك قيد أو دفعة تشير إليه.
        await AssertConstraintViolationAsync(database, $"""
            DELETE FROM crm.LoyaltyAccounts WHERE LoyaltyAccountId = '{accountOne}';
            """);
    }

    /// <summary>
    /// F-49-03: مفتاح الشكوى المركّب إلى الطلب، والمفتاح المركّب للإجراء إلى التعيين، والفهرس الفريد
    /// المُفلتر الذي يسمح بتعيين نشط واحد فقط لكل شكوى ثم يقبل تعيينًا نشطًا بعد إغلاق السابق.
    /// </summary>
    [Fact]
    public async Task Complaint_Composite_Fks_And_Filtered_Index_Enforce_The_Design()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmComplaints");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);

        var orderId = "f1000000-0000-0000-0000-000000000001";
        var customerId = "f1000000-0000-0000-0000-000000000002";
        var complaintId = "f1000000-0000-0000-0000-000000000003";
        await database.ExecuteAsync($"""
            INSERT INTO auth.Users (UserId) VALUES ('f1000000-0000-0000-0000-000000000004');
            INSERT INTO org.Employees (EmployeeId) VALUES ('f1000000-0000-0000-0000-000000000005');

            INSERT INTO online.Orders (OrderId, BranchId, CustomerId)
            VALUES ('{orderId}', NEWID(), '{customerId}');

            INSERT INTO crm.CustomerComplaints
                (CustomerComplaintId, CustomerId, RelatedOrderId, CreatedByUserId)
            VALUES ('{complaintId}', '{customerId}', '{orderId}', 'f1000000-0000-0000-0000-000000000004');
            """);

        // شكوى مرجعة إلى طلب عميل آخر تُرفض، وشكوى بطلب مفقود تُرفض.
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO crm.CustomerComplaints
                (CustomerComplaintId, CustomerId, RelatedOrderId, CreatedByUserId)
            VALUES ('f1000000-0000-0000-0000-000000000011', NEWID(), '{orderId}',
                    'f1000000-0000-0000-0000-000000000004');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO crm.CustomerComplaints
                (CustomerComplaintId, CustomerId, RelatedOrderId, CreatedByUserId)
            VALUES ('f1000000-0000-0000-0000-000000000012', '{customerId}', NEWID(),
                    'f1000000-0000-0000-0000-000000000004');
            """);

        // التعيين النشط الأول يُقبل، وتعيين نشط ثانٍ للشكوى نفسها يُرفض من الفهرس الفريد المُفلتر.
        await database.ExecuteAsync($"""
            INSERT INTO crm.ComplaintAssignments
                (ComplaintAssignmentId, CustomerComplaintId, AssignedEmployeeId, AssignedByUserId, AssignedAtUtc)
            VALUES ('f1000000-0000-0000-0000-000000000021', '{complaintId}',
                    'f1000000-0000-0000-0000-000000000005', 'f1000000-0000-0000-0000-000000000004',
                    '2026-01-01T00:00:00');
            """);
        await AssertUniqueViolationAsync(database, $"""
            INSERT INTO crm.ComplaintAssignments
                (ComplaintAssignmentId, CustomerComplaintId, AssignedEmployeeId, AssignedByUserId, AssignedAtUtc)
            VALUES ('f1000000-0000-0000-0000-000000000022', '{complaintId}',
                    'f1000000-0000-0000-0000-000000000005', 'f1000000-0000-0000-0000-000000000004',
                    '2026-01-01T00:00:00');
            """);

        // إغلاق التعيين الأول ثم إنشاء تعيين نشط جديد مقبول.
        await database.ExecuteAsync($"""
            UPDATE crm.ComplaintAssignments
               SET UnassignedAtUtc = '2026-01-02T00:00:00'
             WHERE ComplaintAssignmentId = 'f1000000-0000-0000-0000-000000000021';

            INSERT INTO crm.ComplaintAssignments
                (ComplaintAssignmentId, CustomerComplaintId, AssignedEmployeeId, AssignedByUserId, AssignedAtUtc)
            VALUES ('f1000000-0000-0000-0000-000000000023', '{complaintId}',
                    'f1000000-0000-0000-0000-000000000005', 'f1000000-0000-0000-0000-000000000004',
                    '2026-01-03T00:00:00');
            """);

        // تعيينان مغلقان لنفس الشكوى مقبولان لأن الفهرس المُفلتر يستثني الصفوف المفلّكة.
        await database.ExecuteAsync($"""
            INSERT INTO crm.ComplaintAssignments
                (ComplaintAssignmentId, CustomerComplaintId, AssignedEmployeeId, AssignedByUserId,
                 AssignedAtUtc, UnassignedAtUtc)
            VALUES
                ('f1000000-0000-0000-0000-000000000024', '{complaintId}',
                 'f1000000-0000-0000-0000-000000000005', 'f1000000-0000-0000-0000-000000000004',
                 '2026-01-04T00:00:00', '2026-01-05T00:00:00'),
                ('f1000000-0000-0000-0000-000000000025', '{complaintId}',
                 'f1000000-0000-0000-0000-000000000005', 'f1000000-0000-0000-0000-000000000004',
                 '2026-01-06T00:00:00', '2026-01-07T00:00:00');
            """);

        // الإجراء المرتبط بتعيين الشكوى نفسها يُقبل، وإجراء بتعيين شكوى أخرى يُرفض، والإجراء بلا
        // تعيين (اختياري) يُقبل.
        await database.ExecuteAsync($"""
            INSERT INTO crm.ComplaintActions
                (ComplaintActionId, CustomerComplaintId, ComplaintAssignmentId, ActionType, ActorUserId)
            VALUES
                ('f1000000-0000-0000-0000-000000000031', '{complaintId}',
                 'f1000000-0000-0000-0000-000000000023', 1, 'f1000000-0000-0000-0000-000000000004'),
                ('f1000000-0000-0000-0000-000000000032', '{complaintId}', NULL, 1,
                 'f1000000-0000-0000-0000-000000000004');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO crm.ComplaintActions
                (ComplaintActionId, CustomerComplaintId, ComplaintAssignmentId, ActionType, ActorUserId)
            VALUES ('f1000000-0000-0000-0000-000000000033', NEWID(),
                    'f1000000-0000-0000-0000-000000000023', 1, 'f1000000-0000-0000-0000-000000000004');
            """);
    }

    /// <summary>
    /// F-49-04: مصفوفة الممثلين الستة إلى auth.Users وorg.Employees — خمسة أعمدة إلزامية ترفض الوالد
    /// المفقود بالخطأ 547، وعمود DecidedByUserId اختياري يقبل الفراغ، مع تطابق صفرية الأعمدة مع
    /// تعريف TD-22.
    /// </summary>
    [Fact]
    public async Task Actor_Fk_Matrix_Enforces_The_Six_Central_Actor_Relationships()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmActors");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);

        var userId = "a2000000-0000-0000-0000-000000000001";
        var employeeId = "b2000000-0000-0000-0000-000000000001";
        await database.ExecuteAsync($"""
            INSERT INTO auth.Users (UserId) VALUES ('{userId}');
            INSERT INTO org.Employees (EmployeeId) VALUES ('{employeeId}');
            """);

        // الصفوف الستة مع ممثلين صحيحين تُقبل جميعها.
        await database.ExecuteAsync($$"""
            INSERT INTO crm.LoyaltyProgramRules
                (LoyaltyProgramRuleId, EarningRulePayload, RedemptionRulePayload, PointsValidityDays,
                 EffectiveFromUtc, EffectiveToUtc, ApprovedByUserId)
            VALUES ('a2000000-0000-0000-0000-000000000011', N'{"schemaVersion":1}', N'{"schemaVersion":1}',
                    30, '2026-01-01T00:00:00', NULL, '{{userId}}');

            INSERT INTO crm.CustomerDuplicateResolutions
                (CustomerDuplicateResolutionId, DuplicateCustomerId, CanonicalCustomerId, DecidedByUserId)
            VALUES ('a2000000-0000-0000-0000-000000000012', NEWID(), NEWID(), '{{userId}}');

            INSERT INTO crm.CustomerComplaints
                (CustomerComplaintId, CustomerId, RelatedOrderId, CreatedByUserId)
            VALUES ('a2000000-0000-0000-0000-000000000013', NEWID(), NULL, '{{userId}}');

            INSERT INTO crm.ComplaintAssignments
                (ComplaintAssignmentId, CustomerComplaintId, AssignedEmployeeId, AssignedByUserId, AssignedAtUtc)
            VALUES ('a2000000-0000-0000-0000-000000000014', NEWID(), '{{employeeId}}', '{{userId}}',
                    '2026-01-01T00:00:00');

            INSERT INTO crm.ComplaintActions
                (ComplaintActionId, CustomerComplaintId, ComplaintAssignmentId, ActionType, ActorUserId)
            VALUES ('a2000000-0000-0000-0000-000000000015', NEWID(), NULL, 1, '{{userId}}');
            """);

        // كل ممثل مفقود يُرفض من العلاقة المقابلة.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.LoyaltyProgramRules
                (LoyaltyProgramRuleId, EarningRulePayload, RedemptionRulePayload, PointsValidityDays,
                 EffectiveFromUtc, EffectiveToUtc, ApprovedByUserId)
            VALUES ('a2000000-0000-0000-0000-000000000021', N'{"schemaVersion":1}', N'{"schemaVersion":1}',
                    30, '2026-01-01T00:00:00', NULL, 'a2000000-0000-0000-0000-000000000099');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.CustomerDuplicateResolutions
                (CustomerDuplicateResolutionId, DuplicateCustomerId, CanonicalCustomerId, DecidedByUserId)
            VALUES ('a2000000-0000-0000-0000-000000000022', NEWID(), NEWID(),
                    'a2000000-0000-0000-0000-000000000099');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.CustomerComplaints
                (CustomerComplaintId, CustomerId, RelatedOrderId, CreatedByUserId)
            VALUES ('a2000000-0000-0000-0000-000000000023', NEWID(), NULL,
                    'a2000000-0000-0000-0000-000000000099');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.ComplaintAssignments
                (ComplaintAssignmentId, CustomerComplaintId, AssignedEmployeeId, AssignedByUserId, AssignedAtUtc)
            VALUES ('a2000000-0000-0000-0000-000000000024', NEWID(), NEWID(),
                    'a2000000-0000-0000-0000-000000000099', '2026-01-01T00:00:00');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.ComplaintAssignments
                (ComplaintAssignmentId, CustomerComplaintId, AssignedEmployeeId, AssignedByUserId, AssignedAtUtc)
            VALUES ('a2000000-0000-0000-0000-000000000025', NEWID(),
                    'b2000000-0000-0000-0000-000000000099',
                    'a2000000-0000-0000-0000-000000000001', '2026-01-01T00:00:00');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.ComplaintActions
                (ComplaintActionId, CustomerComplaintId, ComplaintAssignmentId, ActionType, ActorUserId)
            VALUES ('a2000000-0000-0000-0000-000000000026', NEWID(), NULL, 1,
                    'a2000000-0000-0000-0000-000000000099');
            """);

        // صفرية الأعمدة: DecidedByUserId وحده اختياري ويقبل الفراغ، والخمسة الأخرى إلزامية.
        await database.ExecuteAsync("""
            INSERT INTO crm.CustomerDuplicateResolutions
                (CustomerDuplicateResolutionId, DuplicateCustomerId, CanonicalCustomerId, DecidedByUserId)
            VALUES ('a2000000-0000-0000-0000-000000000031', NEWID(), NEWID(), NULL);
            """);

        var nullability = await database.QueryAsync("""
            SELECT tableName AS TableName, columnName AS ColumnName, isNullable AS IsNullable
            FROM
            (
                SELECT tableRow.name AS tableName,
                       columnRow.name AS columnName,
                       columnRow.is_nullable AS isNullable
                FROM sys.columns AS columnRow
                INNER JOIN sys.tables AS tableRow ON tableRow.object_id = columnRow.object_id
                WHERE columnRow.name IN
                      ('ApprovedByUserId', 'DecidedByUserId', 'CreatedByUserId',
                       'AssignedByUserId', 'ActorUserId', 'AssignedEmployeeId')
            ) AS actorColumns
            ORDER BY tableName, columnName;
            """);

        var notNullActors = nullability
            .Where(column => !Convert.ToBoolean(column["IsNullable"]))
            .Select(column => $"{column["TableName"]}.{column["ColumnName"]}")
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            new[]
            {
                "ComplaintActions.ActorUserId",
                "ComplaintAssignments.AssignedByUserId",
                "ComplaintAssignments.AssignedEmployeeId",
                "CustomerComplaints.CreatedByUserId",
                "LoyaltyProgramRules.ApprovedByUserId",
            },
            notNullActors);

        var nullableActors = nullability
            .Where(column => Convert.ToBoolean(column["IsNullable"]))
            .Select(column => $"{column["TableName"]}.{column["ColumnName"]}")
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(new[] { "CustomerDuplicateResolutions.DecidedByUserId" }, nullableActors);
    }

    private static async Task<
        IReadOnlyList<(
            (string, string, string, string, string, string) Tuple,
            byte DeleteAction,
            bool IsDisabled,
            bool IsNotTrusted)>> LoadForeignKeysAsync(SqlServer2025TestDatabase database)
    {
        var rows = await database.QueryAsync("""
            SELECT SCHEMA_NAME(parentTable.schema_id) AS ParentSchema,
                   parentTable.name AS ParentTable,
                   (SELECT STRING_AGG(parentColumn.name, ',')
                           WITHIN GROUP (ORDER BY keyColumn.constraint_column_id)
                      FROM sys.foreign_key_columns AS keyColumn
                      INNER JOIN sys.columns AS parentColumn
                          ON parentColumn.object_id = keyColumn.parent_object_id
                         AND parentColumn.column_id = keyColumn.parent_column_id
                     WHERE keyColumn.constraint_object_id = foreignKey.object_id) AS ParentColumns,
                   SCHEMA_NAME(referencedTable.schema_id) AS ReferencedSchema,
                   referencedTable.name AS ReferencedTable,
                   (SELECT STRING_AGG(referencedColumn.name, ',')
                           WITHIN GROUP (ORDER BY keyColumn.constraint_column_id)
                      FROM sys.foreign_key_columns AS keyColumn
                      INNER JOIN sys.columns AS referencedColumn
                          ON referencedColumn.object_id = keyColumn.referenced_object_id
                         AND referencedColumn.column_id = keyColumn.referenced_column_id
                     WHERE keyColumn.constraint_object_id = foreignKey.object_id) AS ReferencedColumns,
                   foreignKey.delete_referential_action AS DeleteAction,
                   foreignKey.is_disabled AS IsDisabled,
                   foreignKey.is_not_trusted AS IsNotTrusted
            FROM sys.foreign_keys AS foreignKey
            INNER JOIN sys.tables AS parentTable ON parentTable.object_id = foreignKey.parent_object_id
            INNER JOIN sys.tables AS referencedTable ON referencedTable.object_id = foreignKey.referenced_object_id
            ORDER BY ParentTable, ParentColumns;
            """);

        return rows
            .Select(row => (
                Tuple: (
                    (string)row["ParentSchema"]!,
                    (string)row["ParentTable"]!,
                    (string)row["ParentColumns"]!,
                    (string)row["ReferencedSchema"]!,
                    (string)row["ReferencedTable"]!,
                    (string)row["ReferencedColumns"]!),
                DeleteAction: Convert.ToByte(row["DeleteAction"]),
                IsDisabled: Convert.ToBoolean(row["IsDisabled"]),
                IsNotTrusted: Convert.ToBoolean(row["IsNotTrusted"])))
            .ToArray();
    }

    private static string SortKey((string, string, string, string, string, string) tuple) =>
        $"{tuple.Item1}|{tuple.Item2}|{tuple.Item3}|{tuple.Item4}|{tuple.Item5}|{tuple.Item6}";

    private static void AssertAllNoActionEnabledAndTrusted(
        IReadOnlyList<(
            (string, string, string, string, string, string) Tuple,
            byte DeleteAction,
            bool IsDisabled,
            bool IsNotTrusted)> foreignKeys)
    {
        Assert.All(foreignKeys, entry =>
        {
            Assert.Equal(0, entry.DeleteAction);
            Assert.False(entry.IsDisabled, $"{entry.Tuple.Item1}.{entry.Tuple.Item2} FK must be enabled.");
            Assert.False(entry.IsNotTrusted, $"{entry.Tuple.Item1}.{entry.Tuple.Item2} FK must be trusted.");
        });
    }

    /// <summary>
    /// CHECK أو FOREIGN KEY: SQL Server يعيد الخطأ 547 في كل حالات القيد المخالفة.
    /// </summary>
    private static async Task AssertConstraintViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    /// <summary>
    /// انتهاك مفتاح فريد: SQL Server يرفع 2601 (فهرس فريد) أو 2627 (قيد UNIQUE).
    /// </summary>
    private static async Task AssertUniqueViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Contains(exception.Number, new[] { 2601, 2627 });
    }

    /// <summary>
    /// انتهاك قيد NOT NULL: SQL Server يعيد الخطأ 515 قبل وصول القيمة إلى أي CHECK.
    /// </summary>
    private static async Task AssertNotNullViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(515, exception.Number);
    }
}
