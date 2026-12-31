using System.Linq.Expressions;

namespace Supermarket.Domain.Shared.ValueObjects;

/// <summary>
/// سعر بيع منشور لوحدة منتج مع فترته؛ يستخدمه المركز والفرع حتى يختارا السعر الساري بالقاعدة نفسها.
/// </summary>
/// <remarks>
/// When several prices are effective, the one that started last applies. Of two that started together, the higher
/// version number applies. A price without an end therefore applies again after a temporary one is over (TD-64).
/// </remarks>
public sealed record PublishedPrice
{
    public required Guid ProductId { get; init; }
    public required Guid ProductUnitId { get; init; }
    public required decimal UnitPrice { get; init; }
    public required int VersionNumber { get; init; }
    public required DateTime EffectiveFromUtc { get; init; }
    public DateTime? EffectiveToUtc { get; init; }

    /// <summary>The start belongs to the period and the end does not. An expression, so that a query can use the same rule.</summary>
    public static Expression<Func<PublishedPrice, bool>> IsEffectiveAt(DateTime atUtc)
        => price => price.EffectiveFromUtc <= atUtc && (price.EffectiveToUtc == null || price.EffectiveToUtc > atUtc);
}
