using Branch.Domain.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Operations.Expenses.Persistence;

/// <summary>
/// يضبط طلب المصروف الفرعي ومستنداته التابعة.
/// </summary>
public sealed class ExpenseRequestConfiguration : IEntityTypeConfiguration<ExpenseRequest>
{
    public void Configure(EntityTypeBuilder<ExpenseRequest> builder)
    {
        builder.ToTable("ExpenseRequests", "operations", table =>
        {
            table.HasCheckConstraint("CK_ExpenseRequests_RequestStatus_Code", "[RequestStatus] IN (1,2,3,4,5,6,7)");
            table.HasCheckConstraint("CK_ExpenseRequests_RequestRevisionNumber_Positive", "[RequestRevisionNumber] > 0");
        });
        builder.HasKey(x => x.Id).HasName("PK_ExpenseRequests");
        builder.Property(x => x.Id).HasColumnName("ExpenseRequestId").ValueGeneratedNever();
        builder.Property(x => x.RequestNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.RevisionNumber).HasColumnName("RequestRevisionNumber");
        builder.Property(x => x.EstimatedAmount).HasPrecision(18, 3);
        builder.Property<string>("CurrencyCode").HasColumnType("char(3)").IsUnicode(false).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.RequestedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.Status).HasColumnName("RequestStatus").HasConversion<byte>();
        builder.Property<DateTime?>("ReceivedAtCentralUtc").HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => new { x.SourceBranchId, x.RequestNumber }).IsUnique().HasDatabaseName("UX_ExpenseRequests_SourceBranchId_RequestNumber");
        builder.HasIndex(x => new { x.SourceBranchId, x.OperationId }).IsUnique().HasDatabaseName("UX_ExpenseRequests_SourceBranchId_OperationId");
        builder.HasMany(x => x.Documents).WithOne().HasForeignKey("ExpenseRequestId").OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Documents).HasField("_documents").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يضبط بيانات مستند المصروف الوصفية وبصمته المخزنة.
/// </summary>
public sealed class ExpenseRequestDocumentConfiguration : IEntityTypeConfiguration<ExpenseRequestDocument>
{
    public void Configure(EntityTypeBuilder<ExpenseRequestDocument> builder)
    {
        builder.ToTable("ExpenseRequestDocuments", "operations", table =>
        {
            table.HasCheckConstraint("CK_ExpenseRequestDocuments_DocumentStage_Code", "[DocumentStage] IN (1,2,3,4,5)");
            table.HasCheckConstraint("CK_ExpenseRequestDocuments_SizeBytes_Positive", "[SizeBytes] > 0");
        });
        builder.HasKey(x => x.Id).HasName("PK_ExpenseRequestDocuments");
        builder.Property(x => x.Id).HasColumnName("ExpenseRequestDocumentId").ValueGeneratedNever();
        builder.Property<Guid>("ExpenseRequestId").IsRequired();
        builder.Property(x => x.Stage).HasColumnName("DocumentStage").HasConversion<byte>();
        builder.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
        builder.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.UploadedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.DocumentHash).HasColumnType("binary(32)").IsRequired();
    }
}
