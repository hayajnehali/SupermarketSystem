using Central.Domain.Operations.Expenses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Operations.Expenses.Persistence;

/// <summary>
/// يضبط تخزين فئة المصروف المركزية ورمزها وترتيبها.
/// </summary>
public sealed class ExpenseCategoryConfiguration : IEntityTypeConfiguration<ExpenseCategory>
{
    public void Configure(EntityTypeBuilder<ExpenseCategory> builder)
    {
        builder.ToTable("ExpenseCategories", "operations");
        builder.HasKey(x => x.Id).HasName("PK_ExpenseCategories");
        builder.Property(x => x.Id).HasColumnName("ExpenseCategoryId").ValueGeneratedNever();
        builder.Property(x => x.CategoryCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => x.CategoryCode).IsUnique().HasDatabaseName("UX_ExpenseCategories_CategoryCode");
    }
}
