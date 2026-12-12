using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 موجبة وسالبة لقيود الصفوف المحلية المسمّاة في TD-36 §13 و§15 المخصّصة
/// لنطاق Online/Fulfillment وCRM/Loyalty (F-48-04/F-48-05 وF-49-05): سبعة قيود Central في §15،
/// خمسة عشر قيدًا في §13، وقيدا IsJson وSourceType في §5، وثلاثة قيود Branch في §15؛ مع تحقق كتالوج
/// sys.check_constraints من تطابق 27 اسمًا بالضبط وأنها مفعّلة وموثوقة. عقود DDL معزولة فقط؛ لا يُش
/// منها migration ولا تُعد دليل اعتماد مخطط إنتاجي (قاعدة الخارطة 6).
/// </summary>
public sealed class FulfillmentCrmCheckContractTests
{
    /// <summary>
    /// TD-36 §15: السبعة قيود المركزية للصفوف المحلية في Online/Fulfillment تقبل القيم المعتمدة وترفض
    /// كل قيمة مخالفة بالخطأ 547.
    /// </summary>
    [Fact]
    public async Task Central_Row_Local_Checks_In_Section15_Accept_Approved_Values_And_Reject_Violations()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmCentralSection15");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);

        // الصفوف السبعة المعتمدة: الكمية الموجبة، الرسوم غير السالبة، الفترات الصالحة، المحجوز الأدنى،
        // محاولة الإرسال الأولى، ومدة الاحتفاظ الموجبة.
        await database.ExecuteAsync("""
            INSERT INTO online.CartLines (CartLineId, Quantity)
            VALUES ('e1000000-0000-0000-0000-000000000001', 2.500);

            INSERT INTO online.DeliveryFeeRules
                (DeliveryFeeRuleId, FeeAmount, EffectiveFromUtc, EffectiveToUtc)
            VALUES
                ('e1000000-0000-0000-0000-000000000002', 0.000, '2026-01-01T00:00:00', NULL),
                ('e1000000-0000-0000-0000-000000000003', 1.750, '2026-01-01T00:00:00', '2026-02-01T00:00:00');

            INSERT INTO online.FreeDeliveryRules
                (FreeDeliveryRuleId, ConditionPayload, EffectiveFromUtc, EffectiveToUtc)
            VALUES
                ('e1000000-0000-0000-0000-000000000004', N'{"schemaVersion":1}',
                 '2026-01-01T00:00:00', '2026-03-01T00:00:00');

            INSERT INTO online.StorePolicies (StorePolicyId, MinimumOrderAmount)
            VALUES ('e1000000-0000-0000-0000-000000000005', 0.000);

            INSERT INTO online.NotificationDeliveryAttempts
                (NotificationDeliveryAttemptId, OrderNotificationId, AttemptNumber)
            VALUES ('e1000000-0000-0000-0000-000000000006', NEWID(), 1);

            INSERT INTO fulfillment.PickupRetentionPolicies
                (PickupRetentionPolicyId, RetentionDurationValue)
            VALUES ('e1000000-0000-0000-0000-000000000007', 24);
            """);

        // كل قيمة مخالفة لواحد من القياسات السبعة تُرفض بالخطأ 547.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO online.CartLines (CartLineId, Quantity)
            VALUES ('e1000000-0000-0000-0000-000000000011', 0.000);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO online.DeliveryFeeRules
                (DeliveryFeeRuleId, FeeAmount, EffectiveFromUtc, EffectiveToUtc)
            VALUES ('e1000000-0000-0000-0000-000000000012', -0.001, '2026-01-01T00:00:00', NULL);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO online.DeliveryFeeRules
                (DeliveryFeeRuleId, FeeAmount, EffectiveFromUtc, EffectiveToUtc)
            VALUES ('e1000000-0000-0000-0000-000000000013', 1.000, '2026-02-01T00:00:00', '2026-01-01T00:00:00');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO online.FreeDeliveryRules
                (FreeDeliveryRuleId, ConditionPayload, EffectiveFromUtc, EffectiveToUtc)
            VALUES ('e1000000-0000-0000-0000-000000000014', N'{"schemaVersion":1}',
                    '2026-02-01T00:00:00', '2026-01-01T00:00:00');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO online.StorePolicies (StorePolicyId, MinimumOrderAmount)
            VALUES ('e1000000-0000-0000-0000-000000000015', -0.001);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO online.NotificationDeliveryAttempts
                (NotificationDeliveryAttemptId, OrderNotificationId, AttemptNumber)
            VALUES ('e1000000-0000-0000-0000-000000000016', NEWID(), 0);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO fulfillment.PickupRetentionPolicies
                (PickupRetentionPolicyId, RetentionDurationValue)
            VALUES ('e1000000-0000-0000-0000-000000000017', 0);
            """);
    }

    /// <summary>
    /// F-48-05: قيدا حمولة ConditionPayload في FreeDeliveryRules يقبلان الحدّ الفعلي 8192 بايت ويقبلان
    /// JSON صالحًا، ويرفضان تجاوز الحدّ والنص غير JSON بالخطأ 547.
    /// </summary>
    [Fact]
    public async Task FreeDeliveryRules_ConditionPayload_Checks_Enforce_Json_And_The_8192_Byte_Boundary()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmFreeDeliveryPayload");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);

        // حدّ 8192 بايت بالضبط (8192 ÷ 2 = 4096 محرفًا، منها 8 محرّفات ثابتة) يُقبل.
        // يُصرَّح بنوع nvarchar(max) لأن REPLICATE على نوع غير max تُقطَّع ناتجه عند 4000 محرف.
        await database.ExecuteAsync(FreeDeliveryRuleInsert(
            "f1000000-0000-0000-0000-000000000001",
            """CAST(N'{"k":"' AS nvarchar(max)) + REPLICATE(CAST(N'x' AS nvarchar(max)), 4088) + N'"}'"""));

        // تجاوز الحدّ ببايتين يُرفض من قيد Size.
        await AssertConstraintViolationAsync(database, FreeDeliveryRuleInsert(
            "f1000000-0000-0000-0000-000000000002",
            """CAST(N'{"k":"' AS nvarchar(max)) + REPLICATE(CAST(N'x' AS nvarchar(max)), 4089) + N'"}'"""));

        // JSON صالح ضمن الحدّ يُقبل، ونص غير JSON صغير الحجم يُرفض من قيد IsJson وحده.
        await database.ExecuteAsync(FreeDeliveryRuleInsert(
            "f1000000-0000-0000-0000-000000000003",
            """N'{"schemaVersion":1,"conditionType":1}'"""));
        await AssertConstraintViolationAsync(database, FreeDeliveryRuleInsert(
            "f1000000-0000-0000-0000-000000000004",
            """N'not-a-json-payload'"""));
    }

    /// <summary>
    /// F-48-05/F-49-05: الستة قيود في LoyaltyProgramRules (حمولتا JSON وحجميهما وصلاحية مدة النقاط
    /// والفترة الفعّالة) تقبل القيم المعتمدة وترفض كل مخالفة بالخطأ 547.
    /// </summary>
    [Fact]
    public async Task LoyaltyProgramRules_Payload_Period_And_Duration_Checks_Enforce_The_Approved_Predicates()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmLoyaltyProgramRules");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);
        await database.ExecuteAsync("""
            INSERT INTO auth.Users (UserId) VALUES ('a1000000-0000-0000-0000-000000000001');
            """);

        // الصف المعتمد: حمولتان JSON صالحتان ضمن 16384 بايتًا، مدة نقاط موجبة، ونهاية فترة اختيارية.
        await database.ExecuteAsync($"""
            INSERT INTO crm.LoyaltyProgramRules
                (LoyaltyProgramRuleId, EarningRulePayload, RedemptionRulePayload, PointsValidityDays,
                 EffectiveFromUtc, EffectiveToUtc, ApprovedByUserId)
            VALUES
                ('b1000000-0000-0000-0000-000000000001', N'{ValidLoyaltyPayload}', N'{ValidLoyaltyPayload}',
                 30, '2026-01-01T00:00:00', NULL, 'a1000000-0000-0000-0000-000000000001'),
                ('b1000000-0000-0000-0000-000000000002', N'{ValidLoyaltyPayload}', N'{ValidLoyaltyPayload}',
                 365, '2026-01-01T00:00:00', '2027-01-01T00:00:00', 'a1000000-0000-0000-0000-000000000001');
            """);

        // حدّ 16384 بايتًا بالضبط (16384 ÷ 2 = 8192 محرفًا، منها 8 ثابتة) يُقبل في الحمولة المكتسبة.
        // يُصرَّح بنوع nvarchar(max) لأن REPLICATE على نوع غير max تُقطَّع ناتجه عند 4000 محرف.
        await database.ExecuteAsync(LoyaltyProgramRuleInsert(
            "b1000000-0000-0000-0000-000000000003",
            earningPayload: """CAST(N'{"k":"' AS nvarchar(max)) + REPLICATE(CAST(N'x' AS nvarchar(max)), 8184) + N'"}'"""));

        // تجاوز الحدّ ببايتين يُرفض، والنص غير JSON يُرفض.
        await AssertConstraintViolationAsync(database, LoyaltyProgramRuleInsert(
            "b1000000-0000-0000-0000-000000000004",
            earningPayload: """CAST(N'{"k":"' AS nvarchar(max)) + REPLICATE(CAST(N'x' AS nvarchar(max)), 8185) + N'"}'"""));
        await AssertConstraintViolationAsync(database, LoyaltyProgramRuleInsert(
            "b1000000-0000-0000-0000-000000000005",
            earningPayload: """N'not-json'"""));

        // الحمولة الفيدية نفسها: تجاوز الحدّ ونص غير JSON يُرفضان.
        await AssertConstraintViolationAsync(database, LoyaltyProgramRuleInsert(
            "b1000000-0000-0000-0000-000000000006",
            redemptionPayload: """CAST(N'{"k":"' AS nvarchar(max)) + REPLICATE(CAST(N'x' AS nvarchar(max)), 8185) + N'"}'"""));
        await AssertConstraintViolationAsync(database, LoyaltyProgramRuleInsert(
            "b1000000-0000-0000-0000-000000000007",
            redemptionPayload: """N'not-json'"""));

        // مدة نقاط غير موجبة ونهاية فترة قبل بدايتها يُرفضان.
        await AssertConstraintViolationAsync(database, LoyaltyProgramRuleInsert(
            "b1000000-0000-0000-0000-000000000008",
            pointsValidityDays: "0"));
        await AssertConstraintViolationAsync(database, LoyaltyProgramRuleInsert(
            "b1000000-0000-0000-0000-000000000009",
            effectiveToUtc: "'2025-12-31T00:00:00'"));
    }

    /// <summary>
    /// F-49-05: قيود سجل النقاط (رصيد الدفعة الموجب والمحصور وصلاحية الانتهاء) وقيدي تحقّق الهاتف
    /// تقبل القيم المعتمدة وترفض المخالفات بالخطأ 547.
    /// </summary>
    [Fact]
    public async Task Loyalty_Ledger_And_Phone_Verification_Checks_Enforce_The_Approved_Predicates()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmLoyaltyLedger");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);
        await database.ExecuteAsync("""
            INSERT INTO auth.Users (UserId) VALUES ('a1000000-0000-0000-0000-000000000001');

            INSERT INTO crm.LoyaltyAccounts (LoyaltyAccountId)
            VALUES ('c1000000-0000-0000-0000-000000000001');

            INSERT INTO crm.LoyaltyPointTransactions
                (LoyaltyPointTransactionId, LoyaltyAccountId, SourceType)
            VALUES ('c1000000-0000-0000-0000-000000000002', 'c1000000-0000-0000-0000-000000000001', 1);
            """);

        // دفعة صالحة: رصيد موجب يعادل الرصيد المكتسب وانتهاء بعد التجميع.
        await database.ExecuteAsync("""
            INSERT INTO crm.LoyaltyPointLots
                (LoyaltyPointLotId, LoyaltyAccountId, EarnedPoints, RemainingPoints, EarnedAtUtc, ExpiresAtUtc)
            VALUES
                ('c1000000-0000-0000-0000-000000000011', 'c1000000-0000-0000-0000-000000000001',
                 100.000, 100.000, '2026-01-01T00:00:00', '2027-01-01T00:00:00'),
                ('c1000000-0000-0000-0000-000000000012', 'c1000000-0000-0000-0000-000000000001',
                 50.000, 25.000, '2026-01-01T00:00:00', '2026-06-01T00:00:00');
            """);

        await AssertConstraintViolationAsync(database, LotInsert(earnedPoints: "0.000", remainingPoints: "0.000"));
        await AssertConstraintViolationAsync(database, LotInsert(earnedPoints: "100.000", remainingPoints: "-1.000"));
        await AssertConstraintViolationAsync(database, LotInsert(earnedPoints: "100.000", remainingPoints: "100.001"));
        await AssertConstraintViolationAsync(database, LotInsert(
            earnedAtUtc: "'2026-02-01T00:00:00'", expiresAtUtc: "'2026-01-01T00:00:00'"));

        // تخصيص نقاط موجب صالح ضمن نفس الحساب.
        await database.ExecuteAsync(AllocationInsert(
            "c1000000-0000-0000-0000-000000000021",
            lotId: "c1000000-0000-0000-0000-000000000011",
            transactionId: "c1000000-0000-0000-0000-000000000002"));
        await AssertConstraintViolationAsync(database, AllocationInsert(
            "c1000000-0000-0000-0000-000000000022",
            lotId: "c1000000-0000-0000-0000-000000000011",
            transactionId: "c1000000-0000-0000-0000-000000000002",
            allocatedPoints: "0.000",
            allocationType: "2"));

        // قيودا تحقّق الهاتف: محاولة غير سالبة وفترة صلاحية صحيحة يُقبلان، والمخالفة تُرفض.
        await database.ExecuteAsync("""
            INSERT INTO crm.CustomerPhoneVerifications
                (CustomerPhoneVerificationId, IssuedAtUtc, ExpiresAtUtc, AttemptCount)
            VALUES
                ('d1000000-0000-0000-0000-000000000001', '2026-01-01T00:00:00', '2026-01-01T00:05:00', 0),
                ('d1000000-0000-0000-0000-000000000002', '2026-01-01T00:00:00', '2026-01-01T00:05:00', 3);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.CustomerPhoneVerifications
                (CustomerPhoneVerificationId, IssuedAtUtc, ExpiresAtUtc, AttemptCount)
            VALUES ('d1000000-0000-0000-0000-000000000011', '2026-01-01T00:00:00', '2026-01-01T00:05:00', -1);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.CustomerPhoneVerifications
                (CustomerPhoneVerificationId, IssuedAtUtc, ExpiresAtUtc, AttemptCount)
            VALUES ('d1000000-0000-0000-0000-000000000012', '2026-01-01T00:05:00', '2026-01-01T00:00:00', 1);
            """);
    }

    /// <summary>
    /// F-49-05: قيود CRM الأخرى — حلّ التكرار بعمودين مختلفين، ترتيب فكّ التعيين بعد التعيين، وخريطة
    /// SourceType المغلقة (1..5 مقبولة و0 و6 مرفوضة).
    /// </summary>
    [Fact]
    public async Task Crm_Row_Local_Checks_Enforce_Duplicate_Resolution_Unassignment_And_SourceType()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmRowLocals");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Central);
        await database.ExecuteAsync("""
            INSERT INTO auth.Users (UserId)
            VALUES
                ('a1000000-0000-0000-0000-000000000001'),
                ('a1000000-0000-0000-0000-000000000002');

            INSERT INTO org.Employees (EmployeeId) VALUES ('b1000000-0000-0000-0000-000000000001');

            INSERT INTO online.Orders (OrderId, BranchId, CustomerId)
            VALUES ('e1000000-0000-0000-0000-000000000001', NEWID(), NEWID());

            INSERT INTO crm.LoyaltyAccounts (LoyaltyAccountId)
            VALUES ('c1000000-0000-0000-0000-000000000001');
            """);

        // حلّ التكرار بعمودين مختلفين يُقبل، سواء كان القرار مسجّلًا أم معلّقًا.
        await database.ExecuteAsync("""
            INSERT INTO crm.CustomerDuplicateResolutions
                (CustomerDuplicateResolutionId, DuplicateCustomerId, CanonicalCustomerId, DecidedByUserId)
            VALUES
                ('d1000000-0000-0000-0000-000000000001', NEWID(), NEWID(), NULL),
                ('d1000000-0000-0000-0000-000000000002', NEWID(), NEWID(), 'a1000000-0000-0000-0000-000000000001');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.CustomerDuplicateResolutions
                (CustomerDuplicateResolutionId, DuplicateCustomerId, CanonicalCustomerId, DecidedByUserId)
            VALUES ('d1000000-0000-0000-0000-000000000011', 'f1000000-0000-0000-0000-000000000001',
                    'f1000000-0000-0000-0000-000000000001', NULL);
            """);

        // التعيين النشط والمعيّن لاحقًا يُقبلان، وفكّ التعيين قبل التعيين يُرفض.
        await database.ExecuteAsync("""
            INSERT INTO crm.ComplaintAssignments
                (ComplaintAssignmentId, CustomerComplaintId, AssignedEmployeeId, AssignedByUserId,
                 AssignedAtUtc, UnassignedAtUtc)
            VALUES
                ('d1000000-0000-0000-0000-000000000021', NEWID(), 'b1000000-0000-0000-0000-000000000001',
                 'a1000000-0000-0000-0000-000000000001', '2026-01-01T00:00:00', NULL),
                ('d1000000-0000-0000-0000-000000000022', NEWID(), 'b1000000-0000-0000-0000-000000000001',
                 'a1000000-0000-0000-0000-000000000001', '2026-01-01T00:00:00', '2026-01-02T00:00:00');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.ComplaintAssignments
                (ComplaintAssignmentId, CustomerComplaintId, AssignedEmployeeId, AssignedByUserId,
                 AssignedAtUtc, UnassignedAtUtc)
            VALUES ('d1000000-0000-0000-0000-000000000031', NEWID(), 'b1000000-0000-0000-0000-000000000001',
                    'a1000000-0000-0000-0000-000000000001', '2026-01-02T00:00:00', '2026-01-01T00:00:00');
            """);

        // خريطة SourceType المغلقة: القيم الخمس المعتمدة تُقبل.
        for (var sourceType = 1; sourceType <= 5; sourceType++)
        {
            await database.ExecuteAsync($"""
                INSERT INTO crm.LoyaltyPointTransactions
                    (LoyaltyPointTransactionId, LoyaltyAccountId, SourceType)
                VALUES (NEWID(), 'c1000000-0000-0000-0000-000000000001', {sourceType});
                """);
        }

        // وقيمتا 0 و6 خارج الخريطة تُرفضان بالخطأ 547.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.LoyaltyPointTransactions
                (LoyaltyPointTransactionId, LoyaltyAccountId, SourceType)
            VALUES ('c1000000-0000-0000-0000-000000000041', 'c1000000-0000-0000-0000-000000000001', 0);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO crm.LoyaltyPointTransactions
                (LoyaltyPointTransactionId, LoyaltyAccountId, SourceType)
            VALUES ('c1000000-0000-0000-0000-000000000042', 'c1000000-0000-0000-0000-000000000001', 6);
            """);
    }

    /// <summary>
    /// F-48-04: القيود الثلاثة المخصّصة لقاعدة Branch — كمية الالتقاط المحصّلة وباركود الفحص غير
    /// الفارغ وكمية الإرجاع الموجبة — تقبل القيم المعتمدة وترفض المخالفات بالخطأ 547.
    /// </summary>
    [Fact]
    public async Task Branch_Row_Local_Checks_Accept_Approved_Values_And_Reject_Violations()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmBranchSection15");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(FulfillmentCrmContractSchemas.Branch);

        await database.ExecuteAsync("""
            INSERT INTO fulfillment.PickingLines (PickingLineId, OrderedQuantity, PickedQuantity)
            VALUES
                ('e1000000-0000-0000-0000-000000000001', 5.000, 5.000),
                ('e1000000-0000-0000-0000-000000000002', 5.000, 0.000);

            INSERT INTO fulfillment.PickingLineScans (PickingLineScanId, ScannedBarcode)
            VALUES
                ('e1000000-0000-0000-0000-000000000003', N'6291041500012'),
                ('e1000000-0000-0000-0000-000000000004', N'   6291041500013   ');

            INSERT INTO fulfillment.FailedDeliveryReturnLines
                (FailedDeliveryReturnLineId, FailedDeliveryReturnId, ReturnedQuantity)
            VALUES ('e1000000-0000-0000-0000-000000000005', NEWID(), 1.000);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO fulfillment.PickingLines (PickingLineId, OrderedQuantity, PickedQuantity)
            VALUES ('e1000000-0000-0000-0000-000000000011', 5.000, 5.001);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO fulfillment.PickingLines (PickingLineId, OrderedQuantity, PickedQuantity)
            VALUES ('e1000000-0000-0000-0000-000000000012', 5.000, -1.000);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO fulfillment.PickingLineScans (PickingLineScanId, ScannedBarcode)
            VALUES ('e1000000-0000-0000-0000-000000000013', N'    ');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO fulfillment.FailedDeliveryReturnLines
                (FailedDeliveryReturnLineId, FailedDeliveryReturnId, ReturnedQuantity)
            VALUES ('e1000000-0000-0000-0000-000000000014', NEWID(), 0.000);
            """);
    }

    /// <summary>
    /// كتالوج sys.check_constraints: عقد DDL يسرد بالضبط 27 قيدًا مسمّى (24 Central و3 Branch)
    /// مطابقًا لسجلّي TD-36 وTD-37، دون أي قيد إضافي، وكلها مفعّلة وموثوقة على SQL Server 2025.
    /// </summary>
    [Fact]
    public async Task Contract_Ddl_Check_Catalog_Has_Exactly_The_27_Design_Checks_And_All_Are_Trusted()
    {
        await using var centralDatabase = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmCentralCatalog");
        Assert.StartsWith("17.", centralDatabase.ProductVersion);
        await centralDatabase.ExecuteAsync(FulfillmentCrmContractSchemas.Central);

        var centralChecks = await LoadChecksAsync(centralDatabase);
        Assert.True(
            centralChecks.Select(check => check.Name).ToHashSet(StringComparer.Ordinal)
                .SetEquals(ExpectedCentralCheckNames),
            $"Central CHECK catalog differs. Actual: [{string.Join(", ", centralChecks.Select(check => check.Name).OrderBy(name => name, StringComparer.Ordinal))}].");
        Assert.All(centralChecks, check =>
        {
            Assert.False(check.IsDisabled, $"{check.Table}.{check.Name} CHECK must be enabled.");
            Assert.False(check.IsNotTrusted, $"{check.Table}.{check.Name} CHECK must be trusted.");
            Assert.False(string.IsNullOrWhiteSpace(check.Definition), $"{check.Name} must store a definition.");
        });

        await using var branchDatabase = await SqlServer2025TestDatabase.CreateAsync("FulfillmentCrmBranchCatalog");
        Assert.StartsWith("17.", branchDatabase.ProductVersion);
        await branchDatabase.ExecuteAsync(FulfillmentCrmContractSchemas.Branch);

        var branchChecks = await LoadChecksAsync(branchDatabase);
        Assert.True(
            branchChecks.Select(check => check.Name).ToHashSet(StringComparer.Ordinal)
                .SetEquals(ExpectedBranchCheckNames),
            $"Branch CHECK catalog differs. Actual: [{string.Join(", ", branchChecks.Select(check => check.Name).OrderBy(name => name, StringComparer.Ordinal))}].");
        Assert.All(branchChecks, check =>
        {
            Assert.False(check.IsDisabled, $"{check.Table}.{check.Name} CHECK must be enabled.");
            Assert.False(check.IsNotTrusted, $"{check.Table}.{check.Name} CHECK must be trusted.");
            Assert.False(string.IsNullOrWhiteSpace(check.Definition), $"{check.Name} must store a definition.");
        });
    }

    /// <summary>
    /// التسجيل الكامل لقيود Central الأربعة والعشرين في TD-36 §13/§15 و§5: السبعة قيود في §15،
    /// الخمسة عشر في §13، وقيدا IsJson وSourceType المسردان خارج الجدولين.
    /// </summary>
    private static readonly string[] ExpectedCentralCheckNames =
    {
        "CK_CartLines_Quantity_Positive",
        "CK_DeliveryFeeRules_FeeAmount_NonNegative",
        "CK_DeliveryFeeRules_EffectivePeriod_Valid",
        "CK_FreeDeliveryRules_EffectivePeriod_Valid",
        "CK_StorePolicies_MinimumOrderAmount_NonNegative",
        "CK_NotificationDeliveryAttempts_AttemptNumber_Positive",
        "CK_PickupRetentionPolicies_RetentionDurationValue_Positive",
        "CK_FreeDeliveryRules_ConditionPayload_Size",
        "CK_FreeDeliveryRules_ConditionPayload_IsJson",
        "CK_LoyaltyProgramRules_EarningRulePayload_IsJson",
        "CK_LoyaltyProgramRules_EarningRulePayload_Size",
        "CK_LoyaltyProgramRules_RedemptionRulePayload_IsJson",
        "CK_LoyaltyProgramRules_RedemptionRulePayload_Size",
        "CK_CustomerPhoneVerifications_AttemptCount_NonNegative",
        "CK_CustomerPhoneVerifications_ExpiryPeriod_Valid",
        "CK_LoyaltyProgramRules_PointsValidityDays_Positive",
        "CK_LoyaltyProgramRules_EffectivePeriod_Valid",
        "CK_LoyaltyPointLots_EarnedPoints_Positive",
        "CK_LoyaltyPointLots_RemainingPoints_Bounded",
        "CK_LoyaltyPointLots_ExpiryPeriod_Valid",
        "CK_LoyaltyPointLotAllocations_AllocatedPoints_Positive",
        "CK_ComplaintAssignments_UnassignedAfterAssigned",
        "CK_CustomerDuplicateResolutions_DifferentCustomers",
        "CK_LoyaltyPointTransactions_SourceType_Code",
    };

    /// <summary>
    /// التسجيل الكامل لقيود Branch الثلاثة في TD-36 §15.
    /// </summary>
    private static readonly string[] ExpectedBranchCheckNames =
    {
        "CK_PickingLines_PickedQuantity_Bounded",
        "CK_PickingLineScans_ScannedBarcode_NotEmpty",
        "CK_FailedDeliveryReturnLines_ReturnedQuantity_Positive",
    };

    private const string ValidLoyaltyPayload = """{"schemaVersion":1,"contract":"loyalty-earn-rules/v1"}""";

    private const string ValidLoyaltyPayloadSql = """N'{"schemaVersion":1,"contract":"loyalty-earn-rules/v1"}'""";

    private static string FreeDeliveryRuleInsert(string ruleId, string payloadExpression)
        => $$"""
            INSERT INTO online.FreeDeliveryRules
                (FreeDeliveryRuleId, ConditionPayload, EffectiveFromUtc, EffectiveToUtc)
            VALUES
                ('{{ruleId}}', {{payloadExpression}}, '2026-01-01T00:00:00', '2026-03-01T00:00:00');
            """;

    private static string LoyaltyProgramRuleInsert(
        string ruleId,
        string earningPayload = ValidLoyaltyPayloadSql,
        string redemptionPayload = ValidLoyaltyPayloadSql,
        string pointsValidityDays = "30",
        string effectiveToUtc = "NULL")
        => $$"""
            INSERT INTO crm.LoyaltyProgramRules
                (LoyaltyProgramRuleId, EarningRulePayload, RedemptionRulePayload, PointsValidityDays,
                 EffectiveFromUtc, EffectiveToUtc, ApprovedByUserId)
            VALUES
                ('{{ruleId}}', {{earningPayload}}, {{redemptionPayload}}, {{pointsValidityDays}},
                 '2026-01-01T00:00:00', {{effectiveToUtc}}, 'a1000000-0000-0000-0000-000000000001');
            """;

    private static string LotInsert(
        string earnedPoints = "100.000",
        string remainingPoints = "100.000",
        string earnedAtUtc = "'2026-03-01T00:00:00'",
        string expiresAtUtc = "'2027-03-01T00:00:00'")
        => $$"""
            INSERT INTO crm.LoyaltyPointLots
                (LoyaltyPointLotId, LoyaltyAccountId, EarnedPoints, RemainingPoints, EarnedAtUtc, ExpiresAtUtc)
            VALUES
                (NEWID(), 'c1000000-0000-0000-0000-000000000001', {{earnedPoints}}, {{remainingPoints}},
                 {{earnedAtUtc}}, {{expiresAtUtc}});
            """;

    private static string AllocationInsert(
        string allocationId,
        string lotId,
        string transactionId,
        string allocatedPoints = "10.000",
        string allocationType = "1")
        => $$"""
            INSERT INTO crm.LoyaltyPointLotAllocations
                (LoyaltyPointLotAllocationId, LoyaltyPointLotId, LoyaltyPointTransactionId, LoyaltyAccountId,
                 AllocatedPoints, AllocationType)
            VALUES
                ('{{allocationId}}', '{{lotId}}', '{{transactionId}}',
                 'c1000000-0000-0000-0000-000000000001', {{allocatedPoints}}, {{allocationType}});
            """;

    private static async Task<IReadOnlyList<(string Table, string Name, string Definition, bool IsDisabled, bool IsNotTrusted)>> LoadChecksAsync(
        SqlServer2025TestDatabase database)
    {
        var rows = await database.QueryAsync("""
            SELECT SCHEMA_NAME(tableRow.schema_id) AS SchemaName,
                   tableRow.name AS TableName,
                   checkConstraint.name AS ConstraintName,
                   checkConstraint.definition AS Definition,
                   checkConstraint.is_disabled AS IsDisabled,
                   checkConstraint.is_not_trusted AS IsNotTrusted
            FROM sys.check_constraints AS checkConstraint
            INNER JOIN sys.tables AS tableRow ON tableRow.object_id = checkConstraint.parent_object_id
            ORDER BY checkConstraint.name;
            """);

        return rows
            .Select(row => (
                Table: $"{row["SchemaName"]}.{row["TableName"]}",
                Name: (string)row["ConstraintName"]!,
                Definition: (string)row["Definition"]!,
                IsDisabled: Convert.ToBoolean(row["IsDisabled"]),
                IsNotTrusted: Convert.ToBoolean(row["IsNotTrusted"])))
            .ToArray();
    }

    /// <summary>
    /// CHECK أو FOREIGN KEY أو PRIMARY KEY/UNIQUE: SQL Server يعيد الخطأ 547 في كل حالات القيد المخالفة.
    /// </summary>
    private static async Task AssertConstraintViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }
}
