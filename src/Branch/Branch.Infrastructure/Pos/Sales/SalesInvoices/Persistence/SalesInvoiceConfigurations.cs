using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Pos.Payments.PaymentTransactions;
using Branch.Domain.Pos.Sales.SalesInvoices;
using Branch.Domain.Pos.Shifts.CashierShifts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Supermarket.Infrastructure.Shared.Persistence;

namespace Branch.Infrastructure.Pos.Sales.SalesInvoices.Persistence;

/// <summary>
/// يضبط الفاتورة ويمنع تكرار رقمها أو تكرار البيع نفسه.
/// </summary>
public sealed class SalesInvoiceConfiguration : IEntityTypeConfiguration<SalesInvoice>
{
    public void Configure(EntityTypeBuilder<SalesInvoice> builder)
    {
        builder.Property(x => x.InvoiceNumber).HasMaxLength(40);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.Property(x => x.CancellationReason).HasMaxLength(1000);
        // The sum of exact line amounts; only the final amount is rounded.
        builder.Property(x => x.SubtotalAmount).HasPrecision(18, 6);
        builder.HasIndex(x => x.InvoiceNumber).IsUnique();
        builder.HasIndex(x => new { x.SequenceYear, x.SequenceNumber }).IsUnique();
        builder.HasIndex(x => x.OperationId).IsUnique();
        builder.HasIndex(x => x.CompletedAtUtc);
        builder.HasOne<CashierShift>().WithMany().HasForeignKey(x => x.CashierShiftId);
    }
}

/// <summary>
/// يضبط بند الفاتورة؛ يُحفظ مبلغه بست منازل لأن الكمية والسعر لكل منهما ثلاث.
/// </summary>
public sealed class SalesInvoiceLineConfiguration : IEntityTypeConfiguration<SalesInvoiceLine>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceLine> builder)
    {
        builder.Property(x => x.Sku).HasMaxLength(60);
        builder.ComplexProperty(x => x.ProductName).HasMaxLength(200);
        builder.ComplexProperty(x => x.UnitName).HasMaxLength(80);
        builder.Property(x => x.UnitCode).HasMaxLength(30);
        builder.Property(x => x.ConversionFactorSnapshot).HasPrecision(18, 6);
        builder.Property(x => x.GrossLineAmount).HasPrecision(18, 6);
        builder.Property(x => x.NetLineAmount).HasPrecision(18, 6);
        builder.HasIndex(x => new { x.SalesInvoiceId, x.LineNumber }).IsUnique();
        builder.HasIndex(x => x.ProductId);
    }
}

/// <summary>
/// يربط تخصيص الدفع بدفعته.
/// </summary>
public sealed class SalePaymentAllocationConfiguration : IEntityTypeConfiguration<SalePaymentAllocation>
{
    public void Configure(EntityTypeBuilder<SalePaymentAllocation> builder)
        => builder.HasOne<PaymentTransaction>().WithMany().HasForeignKey(x => x.PaymentTransactionId);
}

/// <summary>
/// يضبط دقة تكلفة البيع ويربطها بالدفعة التي خرجت منها البضاعة.
/// </summary>
public sealed class SalesInvoiceBatchIssueConfiguration : IEntityTypeConfiguration<SalesInvoiceBatchIssue>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceBatchIssue> builder)
    {
        builder.Property(x => x.UnitCostSnapshot).HasPrecision(18, 6);
        builder.Property(x => x.CostAmount).HasPrecision(28, 9);
        builder.HasOne<SalesInvoiceLine>().WithMany().HasForeignKey(x => x.SalesInvoiceLineId);
        builder.HasOne<InventoryBatch>().WithMany()
            .HasForeignKey(x => new { x.InventoryBatchId, x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.Id, x.ProductId, x.ProductUnitId });
    }
}
