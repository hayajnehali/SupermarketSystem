using Central.Application.ProductCatalog.Countries.Requests;
using Central.Application.ProductCatalog.Validators;
using FluentValidation;

namespace Central.Application.ProductCatalog.Countries.Validators;

/// <summary>
/// يفحص مدخلات إنشاء الدولة مبكراً وفق حدود Domain.
/// </summary>
public sealed class CreateCountryRequestValidator : AbstractValidator<CreateCountryRequest>
{
    public CreateCountryRequestValidator()
    {
        RuleFor(x => x.CountryCode).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(x => x.Length == 2 && x.All(char.IsAsciiLetter))
            .WithMessage("Country code must contain exactly two ASCII letters (ISO 3166-1 alpha-2).");
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(100);
    }
}
