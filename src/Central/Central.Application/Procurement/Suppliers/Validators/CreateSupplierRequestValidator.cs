using Central.Application.Procurement.Suppliers.Requests;
using Supermarket.Application.Shared.Validation;
using FluentValidation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Procurement.Suppliers.Validators;

/// <summary>
/// يفحص مدخلات المورد الجديد مبكراً؛ يبقى تفرّد الرمز في الخدمة وقاعدة البيانات.
/// </summary>
public sealed class CreateSupplierRequestValidator : AbstractValidator<CreateSupplierRequest>
{
    public CreateSupplierRequestValidator()
    {
        RuleFor(x => x.SupplierCode).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(x => x == x.Trim()).WithMessageKey(ValidationMessageKeys.SurroundingWhitespace, "Supplier code cannot contain leading or trailing whitespace.")
            .MaximumLength(40);
        RuleFor(x => x.LegalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).MaximumLength(254);
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Address).MaximumLength(500);
    }
}
