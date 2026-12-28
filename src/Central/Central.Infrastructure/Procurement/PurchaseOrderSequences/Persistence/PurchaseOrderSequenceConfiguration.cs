using Central.Domain.Procurement.PurchaseOrderSequences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Procurement.PurchaseOrderSequences.Persistence;

/// <summary>
/// يضمن تسلسلاً واحداً لكل سنة.
/// </summary>
public sealed class PurchaseOrderSequenceConfiguration : IEntityTypeConfiguration<PurchaseOrderSequence>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderSequence> builder)
        => builder.HasIndex(x => x.SequenceYear).IsUnique();
}
