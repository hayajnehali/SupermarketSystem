namespace PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;

/// <summary>
/// عقود DDL المعزولة لجداول Online/Fulfillment وCRM/Loyalty على SQL Server 2025، مشتقّة حرفيًا من
/// TD-22 (تعريفات الأعمدة) و TD-32I §8.1–§8.4 (المفاتيح والعلاقات) و TD-36 §13/§15 (قيود الصفوف
/// المحلية المسمّاة). تغطي Central الجداول الثمانية والعشرين الضرورية لإثبات قيود F-48-04/F-48-05
/// وF-49-01…F-49-05، وBranch الجداول الخمسة لإثبات قيود F-48-01/F-48-04. أسماء القيود والفهارس
/// المكتوبة هنا أسماء أثر اختبارية وفق تسمية TD-26 §2 لأن الوثائق تحدّد فقط أعمدة المفتاح وسلوك
/// الحذف دون تسمية كائن؛ ولا تمثّل اعتماد مخطط إنتاجي (قاعدة الخارطة 6: عقد DDL معزول ليس دليلًا
/// على اعتماد المخطط الإنتاجي، ولا يُش منه migration).
/// </summary>
internal static class FulfillmentCrmContractSchemas
{
    /// <summary>
    /// عقد Central المعزول: أصول auth/org، جداول online للطلبات والتسليم والدفعات، جداول fulfillment
    /// للمهام والنزاعات وسياسات الاستلام، وجدول crm لبرامج الولاء وسجل النقاط والشكاوى والتعيينات.
    /// </summary>
    public const string Central = """
        EXEC(N'CREATE SCHEMA auth;');
        EXEC(N'CREATE SCHEMA org;');
        EXEC(N'CREATE SCHEMA online;');
        EXEC(N'CREATE SCHEMA crm;');
        EXEC(N'CREATE SCHEMA fulfillment;');

        CREATE TABLE auth.Users
        (
            UserId uniqueidentifier NOT NULL CONSTRAINT PK_Users PRIMARY KEY
        );

        CREATE TABLE org.Employees
        (
            EmployeeId uniqueidentifier NOT NULL CONSTRAINT PK_Employees PRIMARY KEY
        );

        CREATE TABLE online.Orders
        (
            OrderId uniqueidentifier NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
            BranchId uniqueidentifier NOT NULL,
            CustomerId uniqueidentifier NOT NULL,
            CONSTRAINT UX_Orders_OrderId_BranchId UNIQUE (OrderId, BranchId),
            CONSTRAINT UX_Orders_OrderId_CustomerId UNIQUE (OrderId, CustomerId)
        );

        CREATE TABLE online.DeliveryAreas
        (
            DeliveryAreaId uniqueidentifier NOT NULL CONSTRAINT PK_DeliveryAreas PRIMARY KEY,
            DeliveryCityId uniqueidentifier NOT NULL,
            CONSTRAINT UX_DeliveryAreas_DeliveryAreaId_DeliveryCityId
                UNIQUE (DeliveryAreaId, DeliveryCityId)
        );

        CREATE TABLE online.OrderDeliveryDetails
        (
            OrderDeliveryDetailId uniqueidentifier NOT NULL CONSTRAINT PK_OrderDeliveryDetails PRIMARY KEY,
            OrderId uniqueidentifier NOT NULL,
            DeliveryAreaId uniqueidentifier NULL,
            DeliveryCityId uniqueidentifier NULL,
            CONSTRAINT FK_OrderDeliveryDetails_DeliveryAreas
                FOREIGN KEY (DeliveryAreaId, DeliveryCityId)
                REFERENCES online.DeliveryAreas (DeliveryAreaId, DeliveryCityId)
                ON DELETE NO ACTION
        );

        CREATE TABLE online.OrderNotifications
        (
            OrderNotificationId uniqueidentifier NOT NULL CONSTRAINT PK_OrderNotifications PRIMARY KEY,
            OrderId uniqueidentifier NOT NULL,
            CustomerId uniqueidentifier NOT NULL,
            CONSTRAINT FK_OrderNotifications_Orders
                FOREIGN KEY (OrderId, CustomerId)
                REFERENCES online.Orders (OrderId, CustomerId)
                ON DELETE NO ACTION
        );

        CREATE TABLE online.NotificationDeliveryAttempts
        (
            NotificationDeliveryAttemptId uniqueidentifier NOT NULL
                CONSTRAINT PK_NotificationDeliveryAttempts PRIMARY KEY,
            OrderNotificationId uniqueidentifier NOT NULL,
            AttemptNumber int NOT NULL,
            CONSTRAINT CK_NotificationDeliveryAttempts_AttemptNumber_Positive CHECK (AttemptNumber > 0)
        );

        CREATE TABLE online.CartLines
        (
            CartLineId uniqueidentifier NOT NULL CONSTRAINT PK_CartLines PRIMARY KEY,
            Quantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_CartLines_Quantity_Positive CHECK (Quantity > 0)
        );

        CREATE TABLE online.DeliveryFeeRules
        (
            DeliveryFeeRuleId uniqueidentifier NOT NULL CONSTRAINT PK_DeliveryFeeRules PRIMARY KEY,
            FeeAmount decimal(18,3) NOT NULL,
            EffectiveFromUtc datetime2(3) NOT NULL,
            EffectiveToUtc datetime2(3) NULL,
            CONSTRAINT CK_DeliveryFeeRules_FeeAmount_NonNegative CHECK (FeeAmount >= 0),
            CONSTRAINT CK_DeliveryFeeRules_EffectivePeriod_Valid
                CHECK (EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc)
        );

        CREATE TABLE online.FreeDeliveryRules
        (
            FreeDeliveryRuleId uniqueidentifier NOT NULL CONSTRAINT PK_FreeDeliveryRules PRIMARY KEY,
            ConditionPayload nvarchar(max) NOT NULL,
            EffectiveFromUtc datetime2(3) NOT NULL,
            EffectiveToUtc datetime2(3) NOT NULL,
            CONSTRAINT CK_FreeDeliveryRules_EffectivePeriod_Valid CHECK (EffectiveToUtc > EffectiveFromUtc),
            CONSTRAINT CK_FreeDeliveryRules_ConditionPayload_Size CHECK (DATALENGTH(ConditionPayload) <= 8192),
            CONSTRAINT CK_FreeDeliveryRules_ConditionPayload_IsJson CHECK (ISJSON(ConditionPayload, OBJECT) = 1)
        );

        CREATE TABLE online.StorePolicies
        (
            StorePolicyId uniqueidentifier NOT NULL CONSTRAINT PK_StorePolicies PRIMARY KEY,
            MinimumOrderAmount decimal(18,3) NOT NULL,
            CONSTRAINT CK_StorePolicies_MinimumOrderAmount_NonNegative CHECK (MinimumOrderAmount >= 0)
        );

        CREATE TABLE fulfillment.FulfillmentTasks
        (
            FulfillmentTaskId uniqueidentifier NOT NULL CONSTRAINT PK_FulfillmentTasks PRIMARY KEY,
            OrderId uniqueidentifier NOT NULL,
            BranchId uniqueidentifier NOT NULL,
            TaskType tinyint NOT NULL,
            CONSTRAINT UX_FulfillmentTasks_OrderId_TaskType UNIQUE (OrderId, TaskType),
            CONSTRAINT FK_FulfillmentTasks_Orders
                FOREIGN KEY (OrderId, BranchId)
                REFERENCES online.Orders (OrderId, BranchId)
                ON DELETE NO ACTION
        );

        CREATE TABLE fulfillment.DeliveryDisputes
        (
            DeliveryDisputeId uniqueidentifier NOT NULL CONSTRAINT PK_DeliveryDisputes PRIMARY KEY,
            OrderId uniqueidentifier NOT NULL,
            CustomerId uniqueidentifier NOT NULL,
            CONSTRAINT FK_DeliveryDisputes_Orders
                FOREIGN KEY (OrderId, CustomerId)
                REFERENCES online.Orders (OrderId, CustomerId)
                ON DELETE NO ACTION
        );

        CREATE TABLE fulfillment.PickupRetentionPolicies
        (
            PickupRetentionPolicyId uniqueidentifier NOT NULL CONSTRAINT PK_PickupRetentionPolicies PRIMARY KEY,
            RetentionDurationValue int NOT NULL,
            CONSTRAINT CK_PickupRetentionPolicies_RetentionDurationValue_Positive
                CHECK (RetentionDurationValue > 0)
        );

        CREATE TABLE crm.LoyaltyAccounts
        (
            LoyaltyAccountId uniqueidentifier NOT NULL CONSTRAINT PK_LoyaltyAccounts PRIMARY KEY
        );

        CREATE TABLE crm.LoyaltyProgramRules
        (
            LoyaltyProgramRuleId uniqueidentifier NOT NULL CONSTRAINT PK_LoyaltyProgramRules PRIMARY KEY,
            EarningRulePayload nvarchar(max) NOT NULL,
            RedemptionRulePayload nvarchar(max) NOT NULL,
            PointsValidityDays int NOT NULL,
            EffectiveFromUtc datetime2(3) NOT NULL,
            EffectiveToUtc datetime2(3) NULL,
            ApprovedByUserId uniqueidentifier NOT NULL,
            CONSTRAINT FK_LoyaltyProgramRules_Users
                FOREIGN KEY (ApprovedByUserId)
                REFERENCES auth.Users (UserId)
                ON DELETE NO ACTION,
            CONSTRAINT CK_LoyaltyProgramRules_EarningRulePayload_IsJson
                CHECK (ISJSON(EarningRulePayload, OBJECT) = 1),
            CONSTRAINT CK_LoyaltyProgramRules_EarningRulePayload_Size
                CHECK (DATALENGTH(EarningRulePayload) <= 16384),
            CONSTRAINT CK_LoyaltyProgramRules_RedemptionRulePayload_IsJson
                CHECK (ISJSON(RedemptionRulePayload, OBJECT) = 1),
            CONSTRAINT CK_LoyaltyProgramRules_RedemptionRulePayload_Size
                CHECK (DATALENGTH(RedemptionRulePayload) <= 16384),
            CONSTRAINT CK_LoyaltyProgramRules_PointsValidityDays_Positive CHECK (PointsValidityDays > 0),
            CONSTRAINT CK_LoyaltyProgramRules_EffectivePeriod_Valid
                CHECK (EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc)
        );

        CREATE TABLE crm.LoyaltyPointTransactions
        (
            LoyaltyPointTransactionId uniqueidentifier NOT NULL
                CONSTRAINT PK_LoyaltyPointTransactions PRIMARY KEY,
            LoyaltyAccountId uniqueidentifier NOT NULL,
            SourceType tinyint NOT NULL,
            CONSTRAINT UX_LoyaltyPointTransactions_LoyaltyPointTransactionId_LoyaltyAccountId
                UNIQUE (LoyaltyPointTransactionId, LoyaltyAccountId),
            CONSTRAINT FK_LoyaltyPointTransactions_LoyaltyAccounts
                FOREIGN KEY (LoyaltyAccountId)
                REFERENCES crm.LoyaltyAccounts (LoyaltyAccountId)
                ON DELETE NO ACTION,
            CONSTRAINT CK_LoyaltyPointTransactions_SourceType_Code CHECK (SourceType IN (1,2,3,4,5))
        );

        CREATE TABLE crm.LoyaltyPointLots
        (
            LoyaltyPointLotId uniqueidentifier NOT NULL CONSTRAINT PK_LoyaltyPointLots PRIMARY KEY,
            LoyaltyAccountId uniqueidentifier NOT NULL,
            EarnedPoints decimal(18,3) NOT NULL,
            RemainingPoints decimal(18,3) NOT NULL,
            EarnedAtUtc datetime2(3) NOT NULL,
            ExpiresAtUtc datetime2(3) NOT NULL,
            CONSTRAINT UX_LoyaltyPointLots_LoyaltyPointLotId_LoyaltyAccountId
                UNIQUE (LoyaltyPointLotId, LoyaltyAccountId),
            CONSTRAINT CK_LoyaltyPointLots_EarnedPoints_Positive CHECK (EarnedPoints > 0),
            CONSTRAINT CK_LoyaltyPointLots_RemainingPoints_Bounded
                CHECK (RemainingPoints >= 0 AND RemainingPoints <= EarnedPoints),
            CONSTRAINT CK_LoyaltyPointLots_ExpiryPeriod_Valid CHECK (ExpiresAtUtc > EarnedAtUtc)
        );

        CREATE TABLE crm.LoyaltyPointLotAllocations
        (
            LoyaltyPointLotAllocationId uniqueidentifier NOT NULL
                CONSTRAINT PK_LoyaltyPointLotAllocations PRIMARY KEY,
            LoyaltyPointLotId uniqueidentifier NOT NULL,
            LoyaltyPointTransactionId uniqueidentifier NOT NULL,
            LoyaltyAccountId uniqueidentifier NOT NULL,
            AllocatedPoints decimal(18,3) NOT NULL,
            AllocationType tinyint NOT NULL,
            CONSTRAINT UX_LoyaltyPointLotAllocations_LoyaltyPointTransactionId_LoyaltyPointLotId_AllocationType
                UNIQUE (LoyaltyPointTransactionId, LoyaltyPointLotId, AllocationType),
            CONSTRAINT FK_LoyaltyPointLotAllocations_LoyaltyAccounts
                FOREIGN KEY (LoyaltyAccountId)
                REFERENCES crm.LoyaltyAccounts (LoyaltyAccountId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_LoyaltyPointLotAllocations_LoyaltyPointLots
                FOREIGN KEY (LoyaltyPointLotId, LoyaltyAccountId)
                REFERENCES crm.LoyaltyPointLots (LoyaltyPointLotId, LoyaltyAccountId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_LoyaltyPointLotAllocations_LoyaltyPointTransactions
                FOREIGN KEY (LoyaltyPointTransactionId, LoyaltyAccountId)
                REFERENCES crm.LoyaltyPointTransactions (LoyaltyPointTransactionId, LoyaltyAccountId)
                ON DELETE NO ACTION,
            CONSTRAINT CK_LoyaltyPointLotAllocations_AllocatedPoints_Positive CHECK (AllocatedPoints > 0)
        );

        CREATE TABLE crm.CustomerPhoneVerifications
        (
            CustomerPhoneVerificationId uniqueidentifier NOT NULL
                CONSTRAINT PK_CustomerPhoneVerifications PRIMARY KEY,
            IssuedAtUtc datetime2(3) NOT NULL,
            ExpiresAtUtc datetime2(3) NOT NULL,
            AttemptCount int NOT NULL,
            CONSTRAINT CK_CustomerPhoneVerifications_AttemptCount_NonNegative CHECK (AttemptCount >= 0),
            CONSTRAINT CK_CustomerPhoneVerifications_ExpiryPeriod_Valid CHECK (ExpiresAtUtc > IssuedAtUtc)
        );

        CREATE TABLE crm.CustomerDuplicateResolutions
        (
            CustomerDuplicateResolutionId uniqueidentifier NOT NULL
                CONSTRAINT PK_CustomerDuplicateResolutions PRIMARY KEY,
            DuplicateCustomerId uniqueidentifier NOT NULL,
            CanonicalCustomerId uniqueidentifier NOT NULL,
            DecidedByUserId uniqueidentifier NULL,
            CONSTRAINT FK_CustomerDuplicateResolutions_Users
                FOREIGN KEY (DecidedByUserId)
                REFERENCES auth.Users (UserId)
                ON DELETE NO ACTION,
            CONSTRAINT CK_CustomerDuplicateResolutions_DifferentCustomers
                CHECK (DuplicateCustomerId <> CanonicalCustomerId)
        );

        CREATE TABLE crm.CustomerComplaints
        (
            CustomerComplaintId uniqueidentifier NOT NULL CONSTRAINT PK_CustomerComplaints PRIMARY KEY,
            CustomerId uniqueidentifier NOT NULL,
            RelatedOrderId uniqueidentifier NULL,
            CreatedByUserId uniqueidentifier NOT NULL,
            CONSTRAINT FK_CustomerComplaints_Orders
                FOREIGN KEY (RelatedOrderId, CustomerId)
                REFERENCES online.Orders (OrderId, CustomerId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_CustomerComplaints_Users
                FOREIGN KEY (CreatedByUserId)
                REFERENCES auth.Users (UserId)
                ON DELETE NO ACTION
        );

        CREATE TABLE crm.ComplaintAssignments
        (
            ComplaintAssignmentId uniqueidentifier NOT NULL CONSTRAINT PK_ComplaintAssignments PRIMARY KEY,
            CustomerComplaintId uniqueidentifier NOT NULL,
            AssignedEmployeeId uniqueidentifier NOT NULL,
            AssignedByUserId uniqueidentifier NOT NULL,
            AssignedAtUtc datetime2(3) NOT NULL,
            UnassignedAtUtc datetime2(3) NULL,
            CONSTRAINT UX_ComplaintAssignments_ComplaintAssignmentId_CustomerComplaintId
                UNIQUE (ComplaintAssignmentId, CustomerComplaintId),
            CONSTRAINT FK_ComplaintAssignments_Employees
                FOREIGN KEY (AssignedEmployeeId)
                REFERENCES org.Employees (EmployeeId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_ComplaintAssignments_Users
                FOREIGN KEY (AssignedByUserId)
                REFERENCES auth.Users (UserId)
                ON DELETE NO ACTION,
            CONSTRAINT CK_ComplaintAssignments_UnassignedAfterAssigned
                CHECK (UnassignedAtUtc IS NULL OR UnassignedAtUtc > AssignedAtUtc)
        );

        CREATE UNIQUE NONCLUSTERED INDEX UX_ComplaintAssignments_CustomerComplaintId
            ON crm.ComplaintAssignments (CustomerComplaintId)
            WHERE UnassignedAtUtc IS NULL;

        CREATE TABLE crm.ComplaintActions
        (
            ComplaintActionId uniqueidentifier NOT NULL CONSTRAINT PK_ComplaintActions PRIMARY KEY,
            CustomerComplaintId uniqueidentifier NOT NULL,
            ComplaintAssignmentId uniqueidentifier NULL,
            ActionType tinyint NOT NULL,
            ActorUserId uniqueidentifier NOT NULL,
            CONSTRAINT FK_ComplaintActions_ComplaintAssignments
                FOREIGN KEY (ComplaintAssignmentId, CustomerComplaintId)
                REFERENCES crm.ComplaintAssignments (ComplaintAssignmentId, CustomerComplaintId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_ComplaintActions_Users
                FOREIGN KEY (ActorUserId)
                REFERENCES auth.Users (UserId)
                ON DELETE NO ACTION
        );
        """;

    /// <summary>
    /// عقد Branch المعزول: جداول fulfillment الثلاثة التي تحمل قيود F-48-04 في Branch، وجدولا المخزون
    /// الهدفين لعلاقتي F-48-01 الاختياريتين، وجدول الفحص الذي يحمل المفتاحين الخارجين الاختياريين.
    /// </summary>
    public const string Branch = """
        EXEC(N'CREATE SCHEMA fulfillment;');
        EXEC(N'CREATE SCHEMA inventory;');

        CREATE TABLE inventory.InventoryMovements
        (
            InventoryMovementId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryMovements PRIMARY KEY
        );

        CREATE TABLE inventory.InventoryQuarantines
        (
            InventoryQuarantineId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryQuarantines PRIMARY KEY
        );

        CREATE TABLE fulfillment.PickingLines
        (
            PickingLineId uniqueidentifier NOT NULL CONSTRAINT PK_PickingLines PRIMARY KEY,
            OrderedQuantity decimal(18,3) NOT NULL,
            PickedQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_PickingLines_PickedQuantity_Bounded
                CHECK (PickedQuantity >= 0 AND PickedQuantity <= OrderedQuantity)
        );

        CREATE TABLE fulfillment.PickingLineScans
        (
            PickingLineScanId uniqueidentifier NOT NULL CONSTRAINT PK_PickingLineScans PRIMARY KEY,
            ScannedBarcode nvarchar(64) NOT NULL,
            CONSTRAINT CK_PickingLineScans_ScannedBarcode_NotEmpty
                CHECK (LEN(LTRIM(RTRIM(ScannedBarcode))) > 0)
        );

        CREATE TABLE fulfillment.FailedDeliveryReturnLines
        (
            FailedDeliveryReturnLineId uniqueidentifier NOT NULL
                CONSTRAINT PK_FailedDeliveryReturnLines PRIMARY KEY,
            FailedDeliveryReturnId uniqueidentifier NOT NULL,
            ReturnedQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_FailedDeliveryReturnLines_ReturnedQuantity_Positive CHECK (ReturnedQuantity > 0)
        );

        CREATE TABLE fulfillment.DeliveryReturnInspections
        (
            DeliveryReturnInspectionId uniqueidentifier NOT NULL
                CONSTRAINT PK_DeliveryReturnInspections PRIMARY KEY,
            FailedDeliveryReturnLineId uniqueidentifier NOT NULL,
            InventoryMovementId uniqueidentifier NULL,
            InventoryQuarantineId uniqueidentifier NULL,
            CONSTRAINT FK_DeliveryReturnInspections_InventoryMovements
                FOREIGN KEY (InventoryMovementId)
                REFERENCES inventory.InventoryMovements (InventoryMovementId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_DeliveryReturnInspections_InventoryQuarantines
                FOREIGN KEY (InventoryQuarantineId)
                REFERENCES inventory.InventoryQuarantines (InventoryQuarantineId)
                ON DELETE NO ACTION
        );
        """;
}
