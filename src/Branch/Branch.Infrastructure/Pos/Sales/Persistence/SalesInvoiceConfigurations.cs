using Branch.Domain.Inventory.Stock;
using Branch.Domain.Pos.Sales;
using Branch.Domain.Pos.Shifts;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Pos.Sales.Persistence;

/// <summary>
/// يضبط عداد أرقام فواتير POS المحلي لكل سنة عمل في الفرع.
/// </summary>
public sealed class InvoiceSequenceConfiguration : IEntityTypeConfiguration<InvoiceSequence>
{
    public void Configure(EntityTypeBuilder<InvoiceSequence> builder)
    {
        builder.ToTable("InvoiceSequences", "sales");
        builder.HasKey(x => x.Id).HasName("PK_InvoiceSequences");
        builder.Property(x => x.Id).HasColumnName("InvoiceSequenceId").ValueGeneratedNever();
        builder.Property(x => x.SequenceYear).IsRequired();
        builder.Property(x => x.LastIssuedNumber).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => x.SequenceYear).IsUnique().HasDatabaseName("UX_InvoiceSequences_SequenceYear");
    }
}

/// <summary>
/// يضبط فاتورة POS المحلية ولقطاتها وخصوماتها ومخصصاتها وتخصيصات الدفعات.
/// </summary>
public sealed class SalesInvoiceConfiguration : IEntityTypeConfiguration<SalesInvoice>
{
    public void Configure(EntityTypeBuilder<SalesInvoice> builder)
    {
        builder.ToTable("SalesInvoices", "sales", table =>
            table.HasCheckConstraint("CK_SalesInvoices_InvoiceStatus_Code", "[InvoiceStatus] IN (1,2,3)"));
        builder.HasKey(x => x.Id).HasName("PK_SalesInvoices");
        builder.Property(x => x.Id).HasColumnName("SalesInvoiceId").ValueGeneratedNever();
        builder.Property(x => x.InvoiceNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.SequenceYear).IsRequired();
        builder.Property(x => x.SequenceNumber).IsRequired();
        builder.Property(x => x.CashierShiftId).IsRequired();
        builder.Property(x => x.CashierEmployeeId).IsRequired();
        builder.Property(x => x.PosDeviceId).HasColumnName("POSDeviceId").IsRequired();
        builder.Property(x => x.CustomerId);
        builder.Property(x => x.Status).HasColumnName("InvoiceStatus").HasConversion<byte>().IsRequired();
        builder.Property(x => x.CurrencyCode).HasColumnType("char(3)").IsRequired();
        builder.Property(x => x.SubtotalAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.FinalAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.CompletedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.CancelledAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.CancelledByEmployeeId);
        builder.Property(x => x.CancellationReason).HasMaxLength(1000);
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.InvoiceNumber).IsUnique().HasDatabaseName("UX_SalesInvoices_InvoiceNumber");
        builder.HasIndex(x => new { x.SequenceYear, x.SequenceNumber }).IsUnique()
            .HasDatabaseName("UX_SalesInvoices_SequenceYear_SequenceNumber");
        builder.HasIndex(x => x.OperationId).IsUnique().HasDatabaseName("UX_SalesInvoices_OperationId");

        builder.HasOne<CashierShift>().WithMany().HasForeignKey(x => x.CashierShiftId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("SalesInvoiceId")
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.PaymentAllocations).WithOne().HasForeignKey("SalesInvoiceId")
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.PaymentAllocations).HasField("_paymentAllocations")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.Discounts).WithOne().HasForeignKey(x => x.SalesInvoiceId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Discounts).HasField("_discounts").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.PrintRecords).WithOne().HasForeignKey(x => x.SalesInvoiceId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.PrintRecords).HasField("_printRecords")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(x => x.DiscountLineAllocations);
        builder.Ignore(x => x.BatchIssues);
        builder.Ignore(x => x.ComponentIssues);
    }
}

/// <summary>
/// يضبط لقطة بند فاتورة POS مع بدائل مفاتيحها وقيود الكميات والمبالغ ومصدر الوزن.
/// </summary>
public sealed class SalesInvoiceLineConfiguration : IEntityTypeConfiguration<SalesInvoiceLine>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceLine> builder)
    {
        builder.ToTable("SalesInvoiceLines", "sales", table =>
        {
            table.HasCheckConstraint("CK_SalesInvoiceLines_Quantity_Positive", "[Quantity] > 0");
            table.HasCheckConstraint("CK_SalesInvoiceLines_BaseQuantity_Positive", "[BaseQuantity] > 0");
            table.HasCheckConstraint("CK_SalesInvoiceLines_ConversionFactorSnapshot_Positive", "[ConversionFactorSnapshot] > 0");
            table.HasCheckConstraint("CK_SalesInvoiceLines_MonetaryAmounts_NonNegative",
                "[UnitPrice] >= 0 AND [GrossLineAmount] >= 0 AND [DiscountAmount] >= 0 AND [NetLineAmount] >= 0");
            table.HasCheckConstraint("CK_SalesInvoiceLines_DiscountAmount_NotAboveGross", "[DiscountAmount] <= [GrossLineAmount]");
            table.HasCheckConstraint("CK_SalesInvoiceLines_NetAmount_MatchesGrossLessDiscount",
                "[NetLineAmount] = [GrossLineAmount] - [DiscountAmount]");
            table.HasCheckConstraint("CK_SalesInvoiceLines_WeightSource_Code", "[WeightSource] IS NULL OR [WeightSource] IN (1,2)");
            table.HasCheckConstraint("CK_SalesInvoiceLines_ManualWeightActor_Consistency",
                "([WeightSource] = 2 AND [ManualWeightEnteredByEmployeeId] IS NOT NULL) OR " +
                "(([WeightSource] IS NULL OR [WeightSource] = 1) AND [ManualWeightEnteredByEmployeeId] IS NULL)");
        });
        builder.HasKey(x => x.Id).HasName("PK_SalesInvoiceLines");
        builder.Property(x => x.Id).HasColumnName("SalesInvoiceLineId").ValueGeneratedNever();
        builder.Property<Guid>("SalesInvoiceId").IsRequired();
        builder.Property(x => x.LineNumber).IsRequired();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProductUnitId).IsRequired();
        builder.Property(x => x.Sku).HasColumnName("SKU").HasMaxLength(60).IsRequired();
        builder.Property(x => x.ProductNameAr).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ProductNameEn).HasMaxLength(200).IsRequired();
        builder.Property(x => x.UnitNameAr).HasMaxLength(80).IsRequired();
        builder.Property(x => x.UnitNameEn).HasMaxLength(80).IsRequired();
        builder.Property(x => x.UnitCode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.BaseQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.ConversionFactorSnapshot).HasPrecision(18, 6).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.GrossLineAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.NetLineAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.ManualWeightEnteredByEmployeeId);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasAlternateKey(x => new { x.Id, x.ProductId, x.ProductUnitId })
            .HasName("AK_SalesInvoiceLines_Line_Product_Unit");
        builder.HasAlternateKey(nameof(SalesInvoiceLine.Id), "SalesInvoiceId")
            .HasName("AK_SalesInvoiceLines_Line_Invoice");
        builder.HasIndex("SalesInvoiceId", nameof(SalesInvoiceLine.LineNumber)).IsUnique()
            .HasDatabaseName("UX_SalesInvoiceLines_Invoice_LineNumber");

        builder.HasOne<BranchProductUnitProjection>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط لقطة قيمة صفة المنتج على بند الفاتورة مع تحقق SQL من مطابقة نوع القيمة ومجموعتها.
/// </summary>
public sealed class SalesInvoiceLineAttributeSnapshotConfiguration
    : IEntityTypeConfiguration<SalesInvoiceLineAttributeSnapshot>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceLineAttributeSnapshot> builder)
    {
        builder.ToTable("SalesInvoiceLineAttributeSnapshots", "sales", table =>
        {
            table.HasCheckConstraint("CK_SalesInvoiceLineAttributeSnapshots_ValueType_Code",
                "[ValueType] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_SalesInvoiceLineAttributeSnapshots_DisplayOrder_NonNegative",
                "[DisplayOrder] >= 0");
            table.HasCheckConstraint("CK_SalesInvoiceLineAttributeSnapshots_ValueGroup_MatchesType",
                "([ValueType] = 1 AND [TextValueAr] IS NOT NULL AND [TextValueEn] IS NOT NULL AND " +
                "[NumberValue] IS NULL AND [BooleanValue] IS NULL AND [DateValue] IS NULL) OR " +
                "([ValueType] = 2 AND [TextValueAr] IS NULL AND [TextValueEn] IS NULL AND " +
                "[NumberValue] IS NOT NULL AND [BooleanValue] IS NULL AND [DateValue] IS NULL) OR " +
                "([ValueType] = 3 AND [TextValueAr] IS NULL AND [TextValueEn] IS NULL AND " +
                "[NumberValue] IS NULL AND [BooleanValue] IS NOT NULL AND [DateValue] IS NULL) OR " +
                "([ValueType] = 4 AND [TextValueAr] IS NULL AND [TextValueEn] IS NULL AND " +
                "[NumberValue] IS NULL AND [BooleanValue] IS NULL AND [DateValue] IS NOT NULL)");
        });
        builder.HasKey(x => x.Id).HasName("PK_SalesInvoiceLineAttributeSnapshots");
        builder.Property(x => x.Id).HasColumnName("SalesInvoiceLineAttributeSnapshotId").ValueGeneratedNever();
        builder.Property<Guid>("SalesInvoiceLineId").IsRequired();
        builder.Property(x => x.AttributeCode).HasMaxLength(80).IsRequired();        builder.Property(x => x.AttributeCode).HasMaxLength(80).IsRequired();
        builder.Property(x => x.AttributeNameAr).HasMaxLength(120).IsRequired();
        builder.Property(x => x.AttributeNameEn).HasMaxLength(120).IsRequired();
        builder.Property(x => x.ValueType).HasColumnName("ValueType").HasConversion<byte>().IsRequired();
        builder.Property(x => x.TextValueAr).HasMaxLength(2000);
        builder.Property(x => x.TextValueEn).HasMaxLength(2000);
        builder.Property(x => x.NumberValue).HasPrecision(18, 6);
        builder.Property(x => x.BooleanValue);
        builder.Property(x => x.DateValue).HasColumnType("date");
        builder.Property(x => x.DisplayOrder).IsRequired();

        builder.HasIndex("SalesInvoiceLineId", nameof(SalesInvoiceLineAttributeSnapshot.AttributeCode)).IsUnique()
            .HasDatabaseName("UX_SalesInvoiceLineAttributeSnapshots_Line_AttributeCode");
        builder.HasOne<SalesInvoiceLine>().WithMany()
            .HasForeignKey("SalesInvoiceLineId")
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط خصم الفاتورة مع مفتاحه البديل المرتبط بالفاتورة ومرجعه الاختياري إلى البند.
/// </summary>
public sealed class SalesInvoiceDiscountConfiguration : IEntityTypeConfiguration<SalesInvoiceDiscount>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceDiscount> builder)
    {
        builder.ToTable("SalesInvoiceDiscounts", "sales", table =>
            table.HasCheckConstraint("CK_SalesInvoiceDiscounts_DiscountSourceType_Code",
                "[DiscountSourceType] IN (1,2,3)"));
        builder.HasKey(x => x.Id).HasName("PK_SalesInvoiceDiscounts");
        builder.Property(x => x.Id).HasColumnName("SalesInvoiceDiscountId").ValueGeneratedNever();
        builder.Property(x => x.SalesInvoiceId).IsRequired();
        builder.Property(x => x.SalesInvoiceLineId);
        builder.Property(x => x.DiscountSourceType).HasColumnName("DiscountSourceType")
            .HasConversion<byte>().IsRequired();
        builder.Property(x => x.SourceDefinitionId);
        builder.Property(x => x.SourceVersion);
        builder.Property(x => x.DiscountDescription).HasMaxLength(300).IsRequired();
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.AppliedAtUtc).HasColumnType("datetime2(3)").IsRequired();

        builder.HasAlternateKey(x => new { x.Id, x.SalesInvoiceId })
            .HasName("AK_SalesInvoiceDiscounts_Discount_Invoice");
        builder.HasOne<SalesInvoiceLine>().WithMany()
            .HasForeignKey(x => x.SalesInvoiceLineId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط حصة البند من خصم السلة مع المفاتيح المركبة التي تثبت ملكية الخصم والبند للفاتورة نفسها.
/// </summary>
public sealed class SalesInvoiceDiscountLineAllocationConfiguration
    : IEntityTypeConfiguration<SalesInvoiceDiscountLineAllocation>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceDiscountLineAllocation> builder)
    {
        builder.ToTable("SalesInvoiceDiscountLineAllocations", "sales", table =>
        {
            table.HasCheckConstraint("CK_SalesInvoiceDiscountLineAllocations_AllocationBasisAmount_Positive",
                "[AllocationBasisAmount] > 0");
            table.HasCheckConstraint("CK_SalesInvoiceDiscountLineAllocations_AllocatedAmount_NonNegative",
                "[AllocatedAmount] >= 0");
        });
        builder.HasKey(x => x.Id).HasName("PK_SalesInvoiceDiscountLineAllocations");
        builder.Property(x => x.Id).HasColumnName("SalesInvoiceDiscountLineAllocationId").ValueGeneratedNever();
        builder.Property(x => x.SalesInvoiceId).IsRequired();
        builder.Property(x => x.SalesInvoiceDiscountId).IsRequired();
        builder.Property(x => x.SalesInvoiceLineId).IsRequired();
        builder.Property(x => x.AllocationBasisAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.AllocatedAmount).HasPrecision(18, 3).IsRequired();

        builder.HasIndex(x => new { x.SalesInvoiceDiscountId, x.SalesInvoiceLineId }).IsUnique()
            .HasDatabaseName("UX_SalesInvoiceDiscountLineAllocations_Discount_Line");
        builder.HasOne<SalesInvoiceDiscount>().WithMany()
            .HasForeignKey(x => new { x.SalesInvoiceDiscountId, x.SalesInvoiceId })
            .HasPrincipalKey(x => new { x.Id, x.SalesInvoiceId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<SalesInvoiceLine>().WithMany()
            .HasForeignKey(x => new { x.SalesInvoiceLineId, x.SalesInvoiceId })
            .HasPrincipalKey(nameof(SalesInvoiceLine.Id), "SalesInvoiceId")
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط إصدار الدفعات الفعلي لبند الفاتورة مع المفاتيح المركبة للمنتج والوحدة والدفعة.
/// </summary>
public sealed class SalesInvoiceBatchIssueConfiguration : IEntityTypeConfiguration<SalesInvoiceBatchIssue>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceBatchIssue> builder)
    {
        builder.ToTable("SalesInvoiceBatchIssues", "sales");
        builder.HasKey(x => x.Id).HasName("PK_SalesInvoiceBatchIssues");
        builder.Property(x => x.Id).HasColumnName("SalesInvoiceBatchIssueId").ValueGeneratedNever();
        builder.Property(x => x.SalesInvoiceLineId).IsRequired();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProductUnitId).IsRequired();
        builder.Property(x => x.InventoryBatchId).IsRequired();
        builder.Property(x => x.QuantityIssued).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.UnitCostSnapshot).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.CostAmount).HasPrecision(18, 3).IsRequired();

        builder.HasAlternateKey(x => new { x.Id, x.SalesInvoiceLineId })
            .HasName("AK_SalesInvoiceBatchIssues_Issue_Line");
        builder.HasOne<SalesInvoiceLine>().WithMany()
            .HasForeignKey(x => new { x.SalesInvoiceLineId, x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.Id, x.ProductId, x.ProductUnitId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<InventoryBatch>().WithMany()
            .HasForeignKey(x => new { x.InventoryBatchId, x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.Id, x.ProductId, x.ProductUnitId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط استهلاك مكونات المنتج المركب من الدفعات مع ربطه ببند الفاتورة والدفعة المحلية.
/// </summary>
public sealed class CompositeSaleComponentIssueConfiguration : IEntityTypeConfiguration<CompositeSaleComponentIssue>
{
    public void Configure(EntityTypeBuilder<CompositeSaleComponentIssue> builder)
    {
        builder.ToTable("CompositeSaleComponentIssues", "sales");
        builder.HasKey(x => x.Id).HasName("PK_CompositeSaleComponentIssues");
        builder.Property(x => x.Id).HasColumnName("CompositeSaleComponentIssueId").ValueGeneratedNever();
        builder.Property(x => x.SalesInvoiceLineId).IsRequired();
        builder.Property(x => x.ComponentProductId).IsRequired();
        builder.Property(x => x.ComponentProductUnitId).IsRequired();
        builder.Property(x => x.InventoryBatchId).IsRequired();
        builder.Property(x => x.QuantityConsumed).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.UnitCostSnapshot).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.CostAmount).HasPrecision(18, 3).IsRequired();

        builder.HasOne<SalesInvoiceLine>().WithMany()
            .HasForeignKey(x => x.SalesInvoiceLineId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<InventoryBatch>().WithMany()
            .HasForeignKey("InventoryBatchId", "ComponentProductId", "ComponentProductUnitId")
            .HasPrincipalKey(nameof(InventoryBatch.Id), nameof(InventoryBatch.ProductId), nameof(InventoryBatch.ProductUnitId))
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط تخصيص جزء من دفعة مؤكدة إلى فاتورة POS.
/// </summary>
public sealed class SalePaymentAllocationConfiguration : IEntityTypeConfiguration<SalePaymentAllocation>
{
    public void Configure(EntityTypeBuilder<SalePaymentAllocation> builder)
    {
        builder.ToTable("SalePaymentAllocations", "sales", table =>
            table.HasCheckConstraint("CK_SalePaymentAllocations_AllocationStatus_Code",
                "[AllocationStatus] IN (1,2,3,4)"));
        builder.HasKey(x => x.Id).HasName("PK_SalePaymentAllocations");
        builder.Property(x => x.Id).HasColumnName("SalePaymentAllocationId").ValueGeneratedNever();
        builder.Property<Guid>("SalesInvoiceId").IsRequired();
        builder.Property(x => x.PaymentTransactionId).IsRequired();
        builder.Property(x => x.PaymentMethodId).IsRequired();
        builder.Property(x => x.AllocatedAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.Status).HasColumnName("AllocationStatus").HasConversion<byte>().IsRequired();
        builder.Property(x => x.AllocatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.OperationId).IsRequired();

        builder.HasOne<Branch.Domain.Pos.Payments.PaymentTransaction>().WithMany()
            .HasForeignKey(x => x.PaymentTransactionId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Branch.Infrastructure.Payments.PaymentMethods.Persistence.BranchPaymentMethodProjection>().WithMany()
            .HasForeignKey(x => x.PaymentMethodId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط سجل طباعة الفاتورة أو إعادة إصدارها.
/// </summary>
public sealed class InvoicePrintRecordConfiguration : IEntityTypeConfiguration<InvoicePrintRecord>
{
    public void Configure(EntityTypeBuilder<InvoicePrintRecord> builder)
    {
        builder.ToTable("InvoicePrintRecords", "sales", table =>
            table.HasCheckConstraint("CK_InvoicePrintRecords_PrintType_Code", "[PrintType] IN (1,2)"));
        builder.HasKey(x => x.Id).HasName("PK_InvoicePrintRecords");
        builder.Property(x => x.Id).HasColumnName("InvoicePrintRecordId").ValueGeneratedNever();
        builder.Property(x => x.SalesInvoiceId).IsRequired();
        builder.Property(x => x.PrintedByEmployeeId).IsRequired();
        builder.Property(x => x.PrintedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.Type).HasColumnName("PrintType").HasConversion<byte>().IsRequired();
        builder.Property(x => x.CopySequence).IsRequired();
        builder.Property(x => x.DeviceId);
    }
}

/// <summary>
/// يضبط طلب إلغاء الفاتورة وحالته المرتبطة بقرار النظام المركزي.
/// </summary>
public sealed class InvoiceCancellationRequestConfiguration : IEntityTypeConfiguration<InvoiceCancellationRequest>
{
    public void Configure(EntityTypeBuilder<InvoiceCancellationRequest> builder)
    {
        builder.ToTable("InvoiceCancellationRequests", "sales", table =>
            table.HasCheckConstraint("CK_InvoiceCancellationRequests_RequestStatus_Code",
                "[RequestStatus] IN (1,2,3,4,5)"));
        builder.HasKey(x => x.Id).HasName("PK_InvoiceCancellationRequests");
        builder.Property(x => x.Id).HasColumnName("InvoiceCancellationRequestId").ValueGeneratedNever();
        builder.Property(x => x.SalesInvoiceId).IsRequired();
        builder.Property(x => x.RequestedByEmployeeId).IsRequired();
        builder.Property(x => x.RequestedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).HasColumnName("RequestStatus").HasConversion<byte>().IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasOne<SalesInvoice>().WithMany().HasForeignKey(x => x.SalesInvoiceId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
