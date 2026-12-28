using Central.Application.Procurement.Suppliers.Requests;
using FluentValidation;

namespace Central.Application.Procurement.Suppliers.Validators;

/// <summary>
/// يفحص سبب إيقاف المورد؛ تبقى حالة المورد في Domain.
/// </summary>
public sealed class SupplierSuspensionRequestValidator : AbstractValidator<SupplierSuspensionRequest>
{
    public SupplierSuspensionRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}
