using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online;

/// <summary>
/// حالة عربة التسوق قبل التحويل إلى طلب أو التخلي عنها.
/// </summary>
public enum CartStatus : byte { Active = 1, ConvertedToOrder = 2, Abandoned = 3 }

/// <summary>
/// سطر عربة تسوق قابل للتعديل قبل تأكيد الطلب.
/// </summary>
public sealed class CartLine : EntityBase
{
    private CartLine() { }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal Quantity { get; private set; }
    public DateTime AddedAtUtc { get; private set; }
    internal static CartLine Create(Guid productId, Guid unitId, decimal quantity, DateTime addedAtUtc)
    {
        if (productId == Guid.Empty || unitId == Guid.Empty) throw new ArgumentException("Product and unit identities are required.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        Cart.EnsureUtc(addedAtUtc, nameof(addedAtUtc));
        return new CartLine { ProductId = productId, ProductUnitId = unitId, Quantity = quantity, AddedAtUtc = addedAtUtc };
    }
    internal void ChangeQuantity(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        Quantity = quantity;
    }
}

/// <summary>
/// جذر عربة العميل المركزية؛ يسمح بتعديل العناصر والفرع قبل التحويل إلى طلب.
/// </summary>
public sealed class Cart : AggregateRoot
{
    private readonly List<CartLine> _lines = [];
    private Cart() { }
    public Guid CustomerId { get; private set; }
    public Guid? SelectedBranchId { get; private set; }
    public CartStatus Status { get; private set; } = CartStatus.Active;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public IReadOnlyCollection<CartLine> GetLines() => _lines.AsReadOnly();

    public static Cart Create(Guid customerId, DateTime createdAtUtc)
    {
        if (customerId == Guid.Empty) throw new ArgumentException("Customer identity is required.", nameof(customerId));
        EnsureUtc(createdAtUtc, nameof(createdAtUtc));
        return new Cart { CustomerId = customerId, CreatedAtUtc = createdAtUtc, UpdatedAtUtc = createdAtUtc };
    }
    public void SelectBranch(Guid? branchId, DateTime updatedAtUtc)
    {
        EnsureActive(); if (branchId == Guid.Empty) throw new ArgumentException("Branch identity cannot be empty when supplied.", nameof(branchId));
        Touch(updatedAtUtc); SelectedBranchId = branchId;
    }
    public CartLine AddLine(Guid productId, Guid unitId, decimal quantity, DateTime addedAtUtc)
    {
        EnsureActive(); Touch(addedAtUtc);
        var line = CartLine.Create(productId, unitId, quantity, addedAtUtc); _lines.Add(line); return line;
    }
    public void ChangeLineQuantity(Guid lineId, decimal quantity, DateTime updatedAtUtc)
    {
        EnsureActive(); Touch(updatedAtUtc); FindLine(lineId).ChangeQuantity(quantity);
    }
    public void RemoveLine(Guid lineId, DateTime updatedAtUtc)
    {
        EnsureActive(); Touch(updatedAtUtc); _lines.Remove(FindLine(lineId));
    }
    public void MarkConvertedToOrder(DateTime updatedAtUtc)
    {
        EnsureActive(); if (_lines.Count == 0) throw new InvalidOperationException("An empty cart cannot become an order.");
        Touch(updatedAtUtc); Status = CartStatus.ConvertedToOrder;
    }
    public void Abandon(DateTime updatedAtUtc) { EnsureActive(); Touch(updatedAtUtc); Status = CartStatus.Abandoned; }
    private CartLine FindLine(Guid id) => id == Guid.Empty ? throw new ArgumentException("Cart line identity cannot be empty.", nameof(id)) :
        _lines.SingleOrDefault(x => x.Id == id) ?? throw new InvalidOperationException("Cart line does not belong to this cart.");
    private void EnsureActive() { if (Status != CartStatus.Active) throw new InvalidOperationException("Only an active cart can be changed."); }
    private void Touch(DateTime atUtc) { EnsureUtc(atUtc, nameof(atUtc)); if (atUtc < UpdatedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); UpdatedAtUtc = atUtc; }
    internal static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
