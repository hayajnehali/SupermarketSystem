using Branch.Domain.Operations.ExpenseExecutions;
using Branch.Domain.Operations.ExpenseRequests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Operations.ExpenseExecutions.Persistence;

/// <summary>
/// يضمن تنفيذاً واحداً لكل طلب مصروف وعدم تكرار العملية داخل الفرع.
/// </summary>
public sealed class ExpenseExecutionConfiguration : IEntityTypeConfiguration<ExpenseExecution>
{
    public void Configure(EntityTypeBuilder<ExpenseExecution> builder)
    {
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.HasOne<ExpenseRequest>().WithMany().HasForeignKey(x => x.ExpenseRequestId);
        builder.HasIndex(x => x.ExpenseRequestId).IsUnique();
        builder.HasIndex(x => new { x.SourceBranchId, x.OperationId }).IsUnique();
    }
}
