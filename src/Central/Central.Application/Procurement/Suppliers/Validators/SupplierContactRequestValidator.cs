using Central.Application.Procurement.Suppliers.Requests;
using FluentValidation;

namespace Central.Application.Procurement.Suppliers.Validators;

/// <summary>
/// يفحص مدخلات جهة الاتصال مبكراً؛ تبقى قاعدة الجهة الأساسية الواحدة في Domain.
/// </summary>
public sealed class SupplierContactRequestValidator : AbstractValidator<SupplierContactRequest>
{
    public SupplierContactRequestValidator()
    {
        RuleFor(x => x.ContactName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Position).MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Email).MaximumLength(254);
    }
}
