using Central.Application.Procurement.Suppliers.Requests;
using FluentValidation;

namespace Central.Application.Procurement.Suppliers.Validators;

/// <summary>
/// يفحص مدخلات تعديل المورد مبكراً؛ تبقى حالة المورد في Domain.
/// </summary>
public sealed class UpdateSupplierRequestValidator : AbstractValidator<UpdateSupplierRequest>
{
    public UpdateSupplierRequestValidator()
    {
        RuleFor(x => x.LegalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).MaximumLength(254);
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Address).MaximumLength(500);
    }
}
