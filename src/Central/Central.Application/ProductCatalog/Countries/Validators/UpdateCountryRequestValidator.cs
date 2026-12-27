using Central.Application.ProductCatalog.Countries.Requests;
using Central.Application.ProductCatalog.Validators;
using FluentValidation;

namespace Central.Application.ProductCatalog.Countries.Validators;

/// <summary>
/// يفحص مدخلات تعديل الدولة مبكراً وفق حدود Domain.
/// </summary>
public sealed class UpdateCountryRequestValidator : AbstractValidator<UpdateCountryRequest>
{
    public UpdateCountryRequestValidator()
        => RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(100);
}
