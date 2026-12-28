using Central.Application.Organization.Employees.Requests;
using FluentValidation;

namespace Central.Application.Organization.Employees.Validators;

/// <summary>
/// يفحص وجود آخر يوم عمل؛ تبقى مقارنته بتاريخ التعيين واليوم في Domain.
/// </summary>
public sealed class EndEmploymentRequestValidator : AbstractValidator<EndEmploymentRequest>
{
    public EndEmploymentRequestValidator()
    {
        RuleFor(x => x.EndDate).NotEmpty();
    }
}
