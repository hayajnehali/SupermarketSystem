using Branch.Domain.Operations.ExpenseRequests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Operations.ExpenseRequests.Persistence;

/// <summary>
/// يضبط أطوال طلب المصروف وتفرّد رقمه وعمليته داخل الفرع.
/// </summary>
public sealed class ExpenseRequestConfiguration : IEntityTypeConfiguration<ExpenseRequest>
{
    public void Configure(EntityTypeBuilder<ExpenseRequest> builder)
    {
        builder.Property(x => x.RequestNumber).HasMaxLength(50);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.HasIndex(x => new { x.SourceBranchId, x.RequestNumber }).IsUnique();
        builder.HasIndex(x => new { x.SourceBranchId, x.OperationId }).IsUnique();
    }
}

/// <summary>
/// يضبط أطوال بيانات مستند المصروف وبصمته بطول ثابت.
/// </summary>
public sealed class ExpenseRequestDocumentConfiguration : IEntityTypeConfiguration<ExpenseRequestDocument>
{
    public void Configure(EntityTypeBuilder<ExpenseRequestDocument> builder)
    {
        builder.Property(x => x.StorageKey).HasMaxLength(500);
        builder.Property(x => x.OriginalFileName).HasMaxLength(255);
        builder.Property(x => x.ContentType).HasMaxLength(100);
        builder.Property(x => x.DocumentHash).HasMaxLength(32).IsFixedLength();
    }
}
