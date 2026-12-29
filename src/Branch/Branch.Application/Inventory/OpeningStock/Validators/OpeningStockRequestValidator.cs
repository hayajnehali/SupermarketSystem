using Branch.Application.Inventory.OpeningStock.Requests;
using FluentValidation;

namespace Branch.Application.Inventory.OpeningStock.Validators;

/// <summary>
/// يفحص وجود المنتج وبنود الرصيد الافتتاحي.
/// </summary>
public sealed class OpeningStockRequestValidator : AbstractValidator<OpeningStockRequest>
{
    public OpeningStockRequestValidator(IValidator<OpeningStockLineRequest> line)
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).NotNull().SetValidator(line);
    }
}
