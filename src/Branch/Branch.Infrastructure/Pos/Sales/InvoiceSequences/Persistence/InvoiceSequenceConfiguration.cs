using Branch.Domain.Pos.Sales.InvoiceSequences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Pos.Sales.InvoiceSequences.Persistence;

/// <summary>
/// يضمن عدّاداً واحداً لكل سنة في قاعدة الفرع.
/// </summary>
public sealed class InvoiceSequenceConfiguration : IEntityTypeConfiguration<InvoiceSequence>
{
    public void Configure(EntityTypeBuilder<InvoiceSequence> builder) => builder.HasIndex(x => x.SequenceYear).IsUnique();
}
