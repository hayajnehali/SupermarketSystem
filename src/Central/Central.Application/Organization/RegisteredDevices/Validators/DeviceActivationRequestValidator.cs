using FluentValidation;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Central.Application.Organization.RegisteredDevices.Validators;

/// <summary>
/// يفحص وجود رمز التفعيل؛ تبقى صحته وصلاحيته في الخدمة وDomain.
/// </summary>
public sealed class DeviceActivationRequestValidator : AbstractValidator<DeviceActivationRequest>
{
    public DeviceActivationRequestValidator() => RuleFor(x => x.ActivationCode).NotEmpty().MaximumLength(50);
}
