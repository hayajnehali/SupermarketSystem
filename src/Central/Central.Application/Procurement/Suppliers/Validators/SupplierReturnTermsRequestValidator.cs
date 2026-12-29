using Central.Application.Procurement.Suppliers.Requests;
using Supermarket.Application.Shared.Validation;
using FluentValidation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Procurement.Suppliers.Validators;

/// <summary>
/// يفحص مدخلات شروط الإرجاع مبكراً؛ يبقى ترتيب الإصدارات وفتراتها في Domain.
/// </summary>
public sealed class SupplierReturnTermsRequestValidator : AbstractValidator<SupplierReturnTermsRequest>
{
    public SupplierReturnTermsRequestValidator()
    {
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
        RuleForEach(x => x.AcceptedReasons).IsInEnum();
        RuleFor(x => x.AcceptedReasons).Must(x => x is null || x.Distinct().Count() == x.Count)
            .WithMessageKey(ValidationMessageKeys.InvalidValue, "Accepted reasons cannot be repeated.");
        RuleFor(x => x.ReturnWindowDays).GreaterThanOrEqualTo(0);
        RuleFor(x => x.GoodsConditionRequirements).MaximumLength(1000);
        RuleFor(x => x.PackagingRequirements).MaximumLength(1000);
        RuleFor(x => x.ExpiryRequirements).MaximumLength(1000);
        RuleFor(x => x.TransportCostResponsibility).IsInEnum();
        RuleFor(x => x.CompensationMethod).IsInEnum();
    }
}
