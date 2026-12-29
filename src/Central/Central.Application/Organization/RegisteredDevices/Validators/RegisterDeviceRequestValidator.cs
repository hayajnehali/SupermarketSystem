using Central.Application.Organization.RegisteredDevices.Requests;
using Supermarket.Application.Shared.Validation;
using FluentValidation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.RegisteredDevices.Validators;

/// <summary>
/// يفحص مدخلات الجهاز الجديد مبكراً؛ تبقى حالة الفرع وتفرّد الرمز في الخدمة.
/// </summary>
public sealed class RegisterDeviceRequestValidator : AbstractValidator<RegisterDeviceRequest>
{
    public RegisterDeviceRequestValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.DeviceCode).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(x => x == x.Trim()).WithMessageKey(ValidationMessageKeys.SurroundingWhitespace, "Device code cannot contain leading or trailing whitespace.")
            .MaximumLength(50);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.DeviceType).IsInEnum();
    }
}
