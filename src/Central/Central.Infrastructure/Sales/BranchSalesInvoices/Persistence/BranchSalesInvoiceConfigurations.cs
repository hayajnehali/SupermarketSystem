using Central.Domain.Organization.Branches;
using Central.Domain.Sales.BranchSalesInvoices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Supermarket.Infrastructure.Shared.Persistence;

namespace Central.Infrastructure.Sales.BranchSalesInvoices.Persistence;

/// <summary>
/// يمنع تكرار فاتورة الفرع في المركز؛ فهرس الرقم غير فريد لأن الفاتورة ذات الرقم المكرر تُحفظ مع تنبيه.
/// </summary>
public sealed class BranchSalesInvoiceConfiguration : IEntityTypeConfiguration<BranchSalesInvoice>
{
    public void Configure(EntityTypeBuilder<BranchSalesInvoice> builder)
    {
        builder.Property(x => x.InvoiceNumber).HasMaxLength(40);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.Property(x => x.SubtotalAmount).HasPrecision(18, 6);
        builder.Property(x => x.IssuesResolutionNote).HasMaxLength(1000);
        builder.HasIndex(x => x.SalesInvoiceId).IsUnique();
        builder.HasIndex(x => new { x.BranchId, x.InvoiceNumber });
        builder.HasIndex(x => new { x.BranchId, x.CompletedAtUtc });
        builder.HasIndex(x => x.CompletedAtUtc);
        builder.HasIndex(x => x.CashierShiftId);
        // No relationship with the shift: the invoices of an open shift arrive before it.
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId);
    }
}

/// <summary>
/// يضبط بند الفاتورة بدقة الفرع؛ لا علاقة مع المنتج لأن البند يُحفظ حتى لو لم يعرفه المركز.
/// </summary>
public sealed class BranchSalesInvoiceLineConfiguration : IEntityTypeConfiguration<BranchSalesInvoiceLine>
{
    public void Configure(EntityTypeBuilder<BranchSalesInvoiceLine> builder)
    {
        builder.Property(x => x.Sku).HasMaxLength(60);
        builder.ComplexProperty(x => x.ProductName).HasMaxLength(200);
        builder.ComplexProperty(x => x.UnitName).HasMaxLength(80);
        builder.Property(x => x.UnitCode).HasMaxLength(30);
        builder.Property(x => x.NetLineAmount).HasPrecision(18, 6);
        builder.Property(x => x.CostAmount).HasPrecision(28, 9);
        builder.HasIndex(x => new { x.BranchSalesInvoiceId, x.LineNumber }).IsUnique();
        builder.HasIndex(x => x.ProductId);
    }
}

/// <summary>
/// يضيف فهرس قراءة الدفعة بهويتها في الفرع.
/// </summary>
public sealed class BranchInvoicePaymentConfiguration : IEntityTypeConfiguration<BranchInvoicePayment>
{
    public void Configure(EntityTypeBuilder<BranchInvoicePayment> builder) => builder.HasIndex(x => x.PaymentTransactionId);
}
