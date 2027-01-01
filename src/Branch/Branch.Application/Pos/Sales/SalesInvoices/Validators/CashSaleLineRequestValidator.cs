using Branch.Application.Inventory;
using Branch.Application.Pos.Sales.SalesInvoices.Requests;
using FluentValidation;

namespace Branch.Application.Pos.Sales.SalesInvoices.Validators;

/// <summary>
/// يفحص المنتج والوحدة والكمية والسعر المعروض؛ عدد المنازل ومصدر الوزن يعتمدان على الوحدة فتفحصهما الخدمة.
/// </summary>
public sealed class CashSaleLineRequestValidator : AbstractValidator<CashSaleLineRequest>
{
    public CashSaleLineRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.ProductUnitId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(InventoryLimits.MaxQuantity);
        RuleFor(x => x.DisplayedUnitPrice).NotNull();
        RuleFor(x => x.WeightSource).IsInEnum();
    }
}
