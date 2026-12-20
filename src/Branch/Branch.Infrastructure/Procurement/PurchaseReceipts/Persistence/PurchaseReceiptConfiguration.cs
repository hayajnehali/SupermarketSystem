using Branch.Domain.Procurement;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Procurement.PurchaseReceipts.Persistence;

/// <summary>
/// يضبط تخزين إيصال الاستلام وبنوده وفق المخطط المعتمد لقاعدة الفرع.
/// </summary>
public sealed class PurchaseReceiptConfiguration : IEntityTypeConfiguration<PurchaseReceipt>
{
    public void Configure(EntityTypeBuilder<PurchaseReceipt> builder)
    {
        builder.ToTable("PurchaseReceipts", "procurement", table =>
        {
            table.HasCheckConstraint("CK_PurchaseReceipts_ReceiptStatus_Code", "[ReceiptStatus] IN (1, 2, 3, 4, 5)");
            table.HasCheckConstraint("CK_PurchaseReceipts_ExceptionalReason_Required", "[IsExceptionalReceipt] = 0 OR NULLIF(LTRIM(RTRIM([ExceptionalReason])), N'') IS NOT NULL");
            table.HasCheckConstraint("CK_PurchaseReceipts_ExceptionApproval_BeforeSubmission", "[IsExceptionalReceipt] = 0 OR [ReceiptStatus] = 1 OR [ExceptionalApprovalId] IS NOT NULL");
            table.HasCheckConstraint("CK_PurchaseReceipts_ApprovalId_OnlyForExceptional", "[ExceptionalApprovalId] IS NULL OR [IsExceptionalReceipt] = 1");
            table.HasCheckConstraint("CK_PurchaseReceipts_PhysicalReceiptActorTimestamp_Paired", "([ReceivedAtUtc] IS NULL AND [ReceivedByEmployeeId] IS NULL) OR ([ReceivedAtUtc] IS NOT NULL AND [ReceivedByEmployeeId] IS NOT NULL)");
            table.HasCheckConstraint("CK_PurchaseReceipts_PhysicalReceipt_RequiredForSubmitted", "[ReceiptStatus] IN (1, 5) OR ([ReceivedAtUtc] IS NOT NULL AND [ReceivedByEmployeeId] IS NOT NULL)");
        });
        builder.HasKey(x => x.Id).HasName("PK_PurchaseReceipts");
        builder.Property(x => x.Id).HasColumnName("PurchaseReceiptId").ValueGeneratedNever();
        builder.Property(x => x.PurchaseOrderId);
        builder.Property(x => x.SupplierId).IsRequired();
        builder.Property(x => x.SourceBranchId).IsRequired();
        builder.Property(x => x.IsExceptionalReceipt).IsRequired();
        builder.Property(x => x.ExceptionalApprovalId);
        builder.Property(x => x.ExceptionalReason).HasMaxLength(500);
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.CreatedByEmployeeId).IsRequired();
        builder.Property(x => x.ReceivedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.ReceivedByEmployeeId);
        builder.Property(x => x.Status).HasColumnName("ReceiptStatus").HasConversion<byte>().IsRequired();
        builder.Property(x => x.SubmittedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => new { x.SourceBranchId, x.Status, x.ReceivedAtUtc }).HasDatabaseName("IX_PurchaseReceipts_SourceBranch_Status_ReceivedAtUtc");
        builder.HasIndex(x => x.PurchaseOrderId).HasDatabaseName("IX_PurchaseReceipts_PurchaseOrderId");
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("PurchaseReceiptId").OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط بنود الاستلام ومفاتيح تتبع المنتج والوحدة والدفعة الواردة.
/// </summary>
public sealed class PurchaseReceiptLineConfiguration : IEntityTypeConfiguration<PurchaseReceiptLine>
{
    public void Configure(EntityTypeBuilder<PurchaseReceiptLine> builder)
    {
        builder.ToTable("PurchaseReceiptLines", "procurement", table =>
        {
            table.HasCheckConstraint("CK_PurchaseReceiptLines_ReceivedQuantity_Positive", "[ReceivedQuantity] > 0");
            table.HasCheckConstraint("CK_PurchaseReceiptLines_AcceptedQuantity_NonNegative", "[AcceptedQuantity] >= 0");
            table.HasCheckConstraint("CK_PurchaseReceiptLines_AcceptedQuantity_NotAboveReceived", "[AcceptedQuantity] <= [ReceivedQuantity]");
            table.HasCheckConstraint("CK_PurchaseReceiptLines_ExcessQuantity_NonNegative", "[ExcessQuantity] >= 0");
            table.HasCheckConstraint("CK_PurchaseReceiptLines_UnitCost_NonNegative", "[UnitCost] >= 0");
        });
        builder.HasKey(x => x.Id).HasName("PK_PurchaseReceiptLines");
        builder.Property(x => x.Id).HasColumnName("PurchaseReceiptLineId").ValueGeneratedNever();
        builder.Property(x => x.PurchaseOrderLineId);
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProductUnitId).IsRequired();
        builder.Property(x => x.OrderedQuantitySnapshot).HasPrecision(18, 3);
        builder.Property(x => x.ReceivedQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.AcceptedQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.ExcessQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.UnitCost).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.ExpiryDate).HasColumnType("date");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasAlternateKey(x => new { x.Id, x.ProductId, x.ProductUnitId }).HasName("AK_PurchaseReceiptLines_Line_Product_Unit");
        builder.HasAlternateKey("PurchaseReceiptId", nameof(PurchaseReceiptLine.Id)).HasName("AK_PurchaseReceiptLines_Receipt_Line");
        builder.HasIndex("PurchaseReceiptId", nameof(PurchaseReceiptLine.ProductId), nameof(PurchaseReceiptLine.ProductUnitId)).HasDatabaseName("IX_PurchaseReceiptLines_Receipt_Product_Unit");
        builder.HasIndex(x => x.PurchaseOrderLineId).HasDatabaseName("IX_PurchaseReceiptLines_PurchaseOrderLineId");
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany().HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId }).OnDelete(DeleteBehavior.NoAction);
    }
}
