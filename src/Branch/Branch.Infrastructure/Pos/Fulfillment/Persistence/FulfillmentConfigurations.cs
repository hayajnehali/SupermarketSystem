using Branch.Domain.Inventory.Quarantines;
using Branch.Domain.Inventory.Stock;
using Branch.Domain.Pos.Fulfillment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Pos.Fulfillment.Persistence;

/// <summary>
/// يمثّل إعداد نسخة مهمة التجهيز المعيّنة للفرع بقيود النوع والحالة والفهارس المعتمدة.
/// </summary>
public sealed class BranchFulfillmentTaskProjectionConfiguration
    : IEntityTypeConfiguration<BranchFulfillmentTaskProjection>
{
    public void Configure(EntityTypeBuilder<BranchFulfillmentTaskProjection> builder)
    {
        builder.ToTable("FulfillmentTasks", "fulfillment", table =>
        {
            table.HasCheckConstraint("CK_FulfillmentTasks_TaskType_Code", "[TaskType] IN (1,2,3)");
            table.HasCheckConstraint("CK_FulfillmentTasks_TaskStatus_Code", "[TaskStatus] IN (1,2,3,4,5)");
        });
        builder.HasKey(x => x.FulfillmentTaskId).HasName("PK_FulfillmentTasks");
        builder.Property(x => x.FulfillmentTaskId).ValueGeneratedNever();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.BranchId).IsRequired();
        builder.Property(x => x.TaskType).IsRequired();
        builder.Property(x => x.TaskStatus).IsRequired();
        builder.Property(x => x.AssignedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.CompletedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => new { x.OrderId, x.TaskType }).IsUnique()
            .HasDatabaseName("UX_FulfillmentTasks_OrderId_TaskType");
        builder.HasIndex(x => new { x.BranchId, x.TaskStatus, x.AssignedAtUtc })
            .HasDatabaseName("IX_FulfillmentTasks_BranchId_TaskStatus_AssignedAtUtc");
    }
}

/// <summary>
/// يمثّل إعداد استثناء التجهيز المحلي بقيود النوع والحالة وفهرس المتابعة.
/// </summary>
public sealed class BranchFulfillmentExceptionProjectionConfiguration
    : IEntityTypeConfiguration<BranchFulfillmentExceptionProjection>
{
    public void Configure(EntityTypeBuilder<BranchFulfillmentExceptionProjection> builder)
    {
        builder.ToTable("FulfillmentExceptions", "fulfillment", table =>
        {
            table.HasCheckConstraint("CK_FulfillmentExceptions_ExceptionType_Code", "[ExceptionType] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_FulfillmentExceptions_ExceptionStatus_Code", "[ExceptionStatus] IN (1,2,3)");
        });
        builder.HasKey(x => x.FulfillmentExceptionId).HasName("PK_FulfillmentExceptions");
        builder.Property(x => x.FulfillmentExceptionId).ValueGeneratedNever();
        builder.Property(x => x.FulfillmentTaskId).IsRequired();
        builder.Property(x => x.OrderLineId).IsRequired();
        builder.Property(x => x.ExceptionType).IsRequired();
        builder.Property(x => x.AffectedQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.ReportedByEmployeeId).IsRequired();
        builder.Property(x => x.ReportedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.ExceptionStatus).IsRequired();

        builder.HasIndex(x => new { x.FulfillmentTaskId, x.ExceptionStatus, x.ReportedAtUtc })
            .HasDatabaseName("IX_FulfillmentExceptions_FulfillmentTaskId_ExceptionStatus_ReportedAtUtc");
    }
}

/// <summary>
/// يمثّل جلسة التقاط الطلب في الفرع مع سطورها ومفاتيحها البديلة.
/// </summary>
public sealed class PickingSessionConfiguration : IEntityTypeConfiguration<PickingSession>
{
    public void Configure(EntityTypeBuilder<PickingSession> builder)
    {
        builder.ToTable("PickingSessions", "fulfillment", table =>
            table.HasCheckConstraint("CK_PickingSessions_SessionStatus_Code", "[SessionStatus] IN (1,2,3,4)"));
        builder.HasKey(x => x.Id).HasName("PK_PickingSessions");
        builder.Property(x => x.Id).HasColumnName("PickingSessionId").ValueGeneratedNever();
        builder.Property(x => x.FulfillmentTaskId).IsRequired();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.PickedByEmployeeId).IsRequired();
        builder.Property(x => x.StartedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.CompletedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.Status).HasColumnName("SessionStatus").HasConversion<byte>().IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.FulfillmentTaskId).IsUnique()
            .HasDatabaseName("UX_PickingSessions_FulfillmentTaskId");
        builder.HasIndex(x => new { x.OrderId, x.StartedAtUtc })
            .HasDatabaseName("IX_PickingSessions_OrderId_StartedAtUtc");
        builder.HasMany(x => x.Lines).WithOne()
            .HasForeignKey("PickingSessionId")
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Lines).HasField("_lines")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يمثّل سطر الالتقاط مع سطور الفحص ومفتاح الجلسة والحد الأعلى للكمية الملتقطة.
/// </summary>
public sealed class PickingLineConfiguration : IEntityTypeConfiguration<PickingLine>
{
    public void Configure(EntityTypeBuilder<PickingLine> builder)
    {
        builder.ToTable("PickingLines", "fulfillment", table =>
        {
            table.HasCheckConstraint("CK_PickingLines_LineStatus_Code", "[LineStatus] IN (1,2,3,4,5)");
            table.HasCheckConstraint("CK_PickingLines_PickedQuantity_Bounded",
                "[PickedQuantity] >= 0 AND [PickedQuantity] <= [OrderedQuantity]");
        });
        builder.HasKey(x => x.Id).HasName("PK_PickingLines");
        builder.Property(x => x.Id).HasColumnName("PickingLineId").ValueGeneratedNever();
        builder.Property<Guid>("PickingSessionId").IsRequired();
        builder.Property(x => x.OrderLineId).IsRequired();
        builder.Property(x => x.OrderedProductId).IsRequired();
        builder.Property(x => x.OrderedQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.PickedProductId);
        builder.Property(x => x.PickedQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.Status).HasColumnName("LineStatus").HasConversion<byte>().IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex("PickingSessionId", nameof(PickingLine.OrderLineId)).IsUnique()
            .HasDatabaseName("UX_PickingLines_PickingSessionId_OrderLineId");
        builder.HasMany(x => x.Scans).WithOne()
            .HasForeignKey("PickingLineId")
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Scans).HasField("_scans")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يمثّل محاولة مسح باركود لسطر التقاط دون حذف أي محاولة سابقة.
/// </summary>
public sealed class PickingLineScanConfiguration : IEntityTypeConfiguration<PickingLineScan>
{
    public void Configure(EntityTypeBuilder<PickingLineScan> builder)
    {
        builder.ToTable("PickingLineScans", "fulfillment", table =>
        {
            table.HasCheckConstraint("CK_PickingLineScans_ScanResult_Code", "[ScanResult] IN (1,2,3)");
            table.HasCheckConstraint("CK_PickingLineScans_ScannedBarcode_NotEmpty",
                "LEN(LTRIM(RTRIM([ScannedBarcode]))) > 0");
        });
        builder.HasKey(x => x.Id).HasName("PK_PickingLineScans");
        builder.Property(x => x.Id).HasColumnName("PickingLineScanId").ValueGeneratedNever();
        builder.Property<Guid>("PickingLineId").IsRequired();
        builder.Property(x => x.ScannedBarcode).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ResolvedProductId);
        builder.Property(x => x.ScanResult).HasColumnName("ScanResult").HasConversion<byte>().IsRequired();
        builder.Property(x => x.ScannedByEmployeeId).IsRequired();
        builder.Property(x => x.ScannedAtUtc).HasColumnType("datetime2(3)").IsRequired();

        builder.HasIndex("PickingLineId", nameof(PickingLineScan.ScannedAtUtc))
            .HasDatabaseName("IX_PickingLineScans_PickingLineId_ScannedAtUtc");
    }
}

/// <summary>
/// يمثّل نسخة إسناد مهمة التوصيل إلى مندوب مع حالة الإسناد.
/// </summary>
public sealed class BranchDeliveryAssignmentProjectionConfiguration
    : IEntityTypeConfiguration<BranchDeliveryAssignmentProjection>
{
    public void Configure(EntityTypeBuilder<BranchDeliveryAssignmentProjection> builder)
    {
        builder.ToTable("DeliveryAssignments", "fulfillment", table =>
            table.HasCheckConstraint("CK_DeliveryAssignments_AssignmentStatus_Code",
                "[AssignmentStatus] IN (1,2,3,4,5)"));
        builder.HasKey(x => x.DeliveryAssignmentId).HasName("PK_DeliveryAssignments");
        builder.Property(x => x.DeliveryAssignmentId).ValueGeneratedNever();
        builder.Property(x => x.FulfillmentTaskId).IsRequired();
        builder.Property(x => x.DeliveryShiftCoordinatorId).IsRequired();
        builder.Property(x => x.DeliveryEmployeeId).IsRequired();
        builder.Property(x => x.AssignedByCoordinatorId).IsRequired();
        builder.Property(x => x.AssignedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.AssignmentStatus).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => new { x.DeliveryShiftCoordinatorId, x.AssignmentStatus })
            .HasDatabaseName("IX_DeliveryAssignments_DeliveryShiftCoordinatorId_AssignmentStatus");
    }
}

/// <summary>
/// يمثّل محاولة تسليم واحدة لكل طلب مع قيد الرقم الواحد وقيد الحالة.
/// </summary>
public sealed class DeliveryAttemptConfiguration : IEntityTypeConfiguration<DeliveryAttempt>
{
    public void Configure(EntityTypeBuilder<DeliveryAttempt> builder)
    {
        builder.ToTable("DeliveryAttempts", "fulfillment", table =>
        {
            table.HasCheckConstraint("CK_DeliveryAttempts_AttemptStatus_Code", "[AttemptStatus] IN (1,2)");
            table.HasCheckConstraint("CK_DeliveryAttempts_AttemptNumber_OnlyOne", "[AttemptNumber] = 1");
        });
        builder.HasKey(x => x.Id).HasName("PK_DeliveryAttempts");
        builder.Property(x => x.Id).HasColumnName("DeliveryAttemptId").ValueGeneratedNever();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.DeliveryAssignmentId).IsRequired();
        builder.Property(x => x.AttemptNumber).IsRequired();
        builder.Property(x => x.Status).HasColumnName("AttemptStatus").HasConversion<byte>().IsRequired();
        builder.Property(x => x.AttemptedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.RecordedByEmployeeId).IsRequired();
        builder.Property(x => x.FailureReason).HasMaxLength(1000);
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.OrderId).IsUnique().HasDatabaseName("UX_DeliveryAttempts_OrderId");
    }
}

/// <summary>
/// يمثّل تسليم طلب الاستلام مرة واحدة لكل مهمة وطلب مع قيود التحقق والحالة.
/// </summary>
public sealed class BranchPickupHandoverProjectionConfiguration
    : IEntityTypeConfiguration<BranchPickupHandoverProjection>
{
    public void Configure(EntityTypeBuilder<BranchPickupHandoverProjection> builder)
    {
        builder.ToTable("PickupHandovers", "fulfillment", table =>
        {
            table.HasCheckConstraint("CK_PickupHandovers_VerificationMethod_Code", "[VerificationMethod] IN (1)");
            table.HasCheckConstraint("CK_PickupHandovers_HandoverStatus_Code", "[HandoverStatus] IN (1,2)");
        });
        builder.HasKey(x => x.PickupHandoverId).HasName("PK_PickupHandovers");
        builder.Property(x => x.PickupHandoverId).ValueGeneratedNever();
        builder.Property(x => x.FulfillmentTaskId).IsRequired();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.HandedOverByEmployeeId).IsRequired();
        builder.Property(x => x.CustomerIdentityVerified).IsRequired();
        builder.Property(x => x.VerificationMethod).IsRequired();
        builder.Property(x => x.HandedOverAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.HandoverStatus).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasIndex(x => x.FulfillmentTaskId).IsUnique()
            .HasDatabaseName("UX_PickupHandovers_FulfillmentTaskId");
        builder.HasIndex(x => x.OrderId).IsUnique()
            .HasDatabaseName("UX_PickupHandovers_OrderId");
    }
}

/// <summary>
/// يمثّل سجل إعادة الطلب بعد فشل التسليم مع سطوره المحلية.
/// </summary>
public sealed class FailedDeliveryReturnConfiguration : IEntityTypeConfiguration<FailedDeliveryReturn>
{
    public void Configure(EntityTypeBuilder<FailedDeliveryReturn> builder)
    {
        builder.ToTable("FailedDeliveryReturns", "fulfillment", table =>
            table.HasCheckConstraint("CK_FailedDeliveryReturns_ReturnStatus_Code", "[ReturnStatus] IN (1,2,3,4,5)"));
        builder.HasKey(x => x.Id).HasName("PK_FailedDeliveryReturns");
        builder.Property(x => x.Id).HasColumnName("FailedDeliveryReturnId").ValueGeneratedNever();
        builder.Property(x => x.DeliveryAttemptId).IsRequired();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.ReceivedByEmployeeId).IsRequired();
        builder.Property(x => x.ReceivedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.Status).HasColumnName("ReturnStatus").HasConversion<byte>().IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.DeliveryAttemptId).IsUnique()
            .HasDatabaseName("UX_FailedDeliveryReturns_DeliveryAttemptId");
        builder.HasOne<DeliveryAttempt>().WithMany()
            .HasForeignKey(x => x.DeliveryAttemptId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(x => x.Lines).WithOne()
            .HasForeignKey("FailedDeliveryReturnId")
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Lines).HasField("_lines")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(x => x.Inspections);
    }
}

/// <summary>
/// يمثّل سطر كمية معادة من محاولة تسليم فاشلة مع قيد الكمية الموجبة.
/// </summary>
public sealed class FailedDeliveryReturnLineConfiguration : IEntityTypeConfiguration<FailedDeliveryReturnLine>
{
    public void Configure(EntityTypeBuilder<FailedDeliveryReturnLine> builder)
    {
        builder.ToTable("FailedDeliveryReturnLines", "fulfillment", table =>
            table.HasCheckConstraint("CK_FailedDeliveryReturnLines_ReturnedQuantity_Positive",
                "[ReturnedQuantity] > 0"));
        builder.HasKey(x => x.Id).HasName("PK_FailedDeliveryReturnLines");
        builder.Property(x => x.Id).HasColumnName("FailedDeliveryReturnLineId").ValueGeneratedNever();
        builder.Property<Guid>("FailedDeliveryReturnId").IsRequired();
        builder.Property(x => x.OrderLineId).IsRequired();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProductUnitId).IsRequired();
        builder.Property(x => x.ReturnedQuantity).HasPrecision(18, 3).IsRequired();

        builder.HasIndex("FailedDeliveryReturnId", nameof(FailedDeliveryReturnLine.OrderLineId)).IsUnique()
            .HasDatabaseName("UX_FailedDeliveryReturnLines_FailedDeliveryReturnId_OrderLineId");
    }
}

/// <summary>
/// يمثّل نتيجة فحص سطر مرتجع تسليم فاشل مع ربط اختياري بحركة مخزون أو حجر محلي.
/// </summary>
public sealed class DeliveryReturnInspectionConfiguration : IEntityTypeConfiguration<DeliveryReturnInspection>
{
    public void Configure(EntityTypeBuilder<DeliveryReturnInspection> builder)
    {
        builder.ToTable("DeliveryReturnInspections", "fulfillment", table =>
            table.HasCheckConstraint("CK_DeliveryReturnInspections_InspectionOutcome_Code",
                "[InspectionOutcome] IN (1,2,3)"));
        builder.HasKey(x => x.Id).HasName("PK_DeliveryReturnInspections");
        builder.Property(x => x.Id).HasColumnName("DeliveryReturnInspectionId").ValueGeneratedNever();
        builder.Ignore(x => x.InspectedQuantity);
        builder.Property(x => x.ReturnLineId).HasColumnName("FailedDeliveryReturnLineId").IsRequired();
        builder.Property(x => x.Outcome).HasColumnName("InspectionOutcome").HasConversion<byte>().IsRequired();
        builder.Property(x => x.InspectedByEmployeeId).IsRequired();
        builder.Property(x => x.InspectedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property<string?>("Notes").HasMaxLength(1000);
        builder.Property<Guid?>("InventoryMovementId");
        builder.Property<Guid?>("InventoryQuarantineId");

        builder.HasIndex(x => new { x.ReturnLineId, x.InspectedAtUtc })
            .HasDatabaseName("IX_DeliveryReturnInspections_FailedDeliveryReturnLineId_InspectedAtUtc");
        builder.HasOne<FailedDeliveryReturnLine>().WithMany()
            .HasForeignKey(x => x.ReturnLineId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<InventoryMovement>().WithMany()
            .HasForeignKey("InventoryMovementId")
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<InventoryQuarantine>().WithMany()
            .HasForeignKey("InventoryQuarantineId")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
