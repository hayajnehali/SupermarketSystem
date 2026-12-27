using Branch.Domain.Procurement.PurchaseRequests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Procurement.PurchaseRequests.Persistence;

/// <summary>
/// يضبط طول سبب طلب الشراء وفهرس متابعته حسب الحالة.
/// </summary>
public sealed class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequest>
{
    public void Configure(EntityTypeBuilder<PurchaseRequest> builder)
    {
        builder.Property(x => x.RequestReason).HasMaxLength(500);
        builder.HasIndex(x => new { x.Status, x.SubmittedAtUtc });
    }
}

/// <summary>
/// يضبط طول سبب بند طلب الشراء وفهرس المنتج والوحدة داخل الطلب.
/// </summary>
public sealed class PurchaseRequestLineConfiguration : IEntityTypeConfiguration<PurchaseRequestLine>
{
    public void Configure(EntityTypeBuilder<PurchaseRequestLine> builder)
    {
        builder.Property(x => x.LineReason).HasMaxLength(500);
        builder.HasIndex(x => new { x.PurchaseRequestId, x.ProductId, x.ProductUnitId });
    }
}
