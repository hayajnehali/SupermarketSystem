using Central.Domain.Procurement.PurchaseReceiptReviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Procurement.PurchaseReceiptReviews.Persistence;

/// <summary>
/// يضمن مراجعة واحدة لكل استلام، تتبعها قراراته.
/// </summary>
public sealed class PurchaseReceiptReviewConfiguration : IEntityTypeConfiguration<PurchaseReceiptReview>
{
    public void Configure(EntityTypeBuilder<PurchaseReceiptReview> builder)
        => builder.HasIndex(x => x.SourcePurchaseReceiptId).IsUnique();
}

/// <summary>
/// يضبط طول سبب القرار.
/// </summary>
public sealed class PurchaseReceiptDecisionConfiguration : IEntityTypeConfiguration<PurchaseReceiptDecision>
{
    public void Configure(EntityTypeBuilder<PurchaseReceiptDecision> builder)
        => builder.Property(x => x.Reason).HasMaxLength(1000);
}

/// <summary>
/// يضبط طول سبب قرار البند.
/// </summary>
public sealed class PurchaseReceiptDecisionLineConfiguration : IEntityTypeConfiguration<PurchaseReceiptDecisionLine>
{
    public void Configure(EntityTypeBuilder<PurchaseReceiptDecisionLine> builder)
        => builder.Property(x => x.Reason).HasMaxLength(500);
}
