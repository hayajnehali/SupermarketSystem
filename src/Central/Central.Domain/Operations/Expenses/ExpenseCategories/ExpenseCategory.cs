using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Operations.Expenses.ExpenseCategories;

/// <summary>
/// جذر فئة مصروف مركزية قابلة للإيقاف دون حذف تاريخها.
/// </summary>
public sealed class ExpenseCategory : AggregateRoot
{
    private ExpenseCategory() { }
    public string CategoryCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public int DisplayOrder { get; private set; }
    public static ExpenseCategory Create(string code, string name, int order, string? description = null)
    { EnsureRequiredText(code, 50, nameof(code)); EnsureRequiredText(name, 150, nameof(name)); if (order < 0) throw new ArgumentOutOfRangeException(nameof(order)); if (description?.Length > 500) throw new ArgumentOutOfRangeException(nameof(description)); return new() { CategoryCode = code, Name = name, DisplayOrder = order, Description = description, IsActive = true }; }
    public void Deactivate() { if (!IsActive) throw new InvalidOperationException("Category is already inactive."); IsActive = false; }
    private static void EnsureRequiredText(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
}
