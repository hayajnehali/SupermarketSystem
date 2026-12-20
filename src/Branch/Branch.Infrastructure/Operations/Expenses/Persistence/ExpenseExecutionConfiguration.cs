using Branch.Domain.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Operations.Expenses.Persistence;

/// <summary>
/// يضبط سجل تنفيذ المصروف الفرعي ويربطه بطلبه المحلي.
/// </summary>
public sealed class ExpenseExecutionConfiguration : IEntityTypeConfiguration<ExpenseExecution>
{
    public void Configure(EntityTypeBuilder<ExpenseExecution> builder)
    {
        builder.ToTable("ExpenseExecutions", "operations", table =>
            table.HasCheckConstraint("CK_ExpenseExecutions_ExecutionStatus_Code", "[ExecutionStatus] IN (1,2,3)"));
        builder.HasKey(x => x.Id).HasName("PK_ExpenseExecutions");
        builder.Property(x => x.Id).HasColumnName("ExpenseExecutionId").ValueGeneratedNever();
        builder.Property(x => x.ActualAmount).HasPrecision(18, 3);
        builder.Property<string>("CurrencyCode").HasColumnType("char(3)").IsUnicode(false).IsRequired();
        builder.Property(x => x.ExecutedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.Status).HasColumnName("ExecutionStatus").HasConversion<byte>();
        builder.Property<Guid?>("ReviewedByUserId");
        builder.Property<DateTime?>("ReviewedAtUtc").HasColumnType("datetime2(3)");
        builder.Property<string?>("ReviewReason").HasMaxLength(1000);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => x.ExpenseRequestId).IsUnique().HasDatabaseName("UX_ExpenseExecutions_ExpenseRequestId");
        builder.HasIndex(x => new { x.SourceBranchId, x.OperationId }).IsUnique().HasDatabaseName("UX_ExpenseExecutions_SourceBranchId_OperationId");
        builder.HasOne<ExpenseRequest>().WithMany().HasForeignKey(x => x.ExpenseRequestId).OnDelete(DeleteBehavior.NoAction);
    }
}
