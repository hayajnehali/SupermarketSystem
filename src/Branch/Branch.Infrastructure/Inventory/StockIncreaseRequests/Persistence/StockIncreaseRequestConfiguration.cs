using Branch.Domain.Inventory.StockIncreaseRequests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.StockIncreaseRequests.Persistence;

/// <summary>
/// يضبط طول سبب طلب زيادة المخزون.
/// </summary>
public sealed class StockIncreaseRequestConfiguration : IEntityTypeConfiguration<StockIncreaseRequest>
{
    public void Configure(EntityTypeBuilder<StockIncreaseRequest> builder)
        => builder.Property(x => x.Reason).HasMaxLength(1000);
}
