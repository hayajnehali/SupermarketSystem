using Central.Application.Abstractions;
using Central.Application.Organization.Branches.Repositories;
using Central.Application.Organization.RegisteredDevices.DTOs;
using Central.Application.Organization.RegisteredDevices.Errors;
using Central.Application.Organization.RegisteredDevices.Repositories;
using Central.Application.Organization.RegisteredDevices.Requests;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Organization.RegisteredDevices;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Security;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Central.Application.Organization.RegisteredDevices.Services;

/// <summary>
/// ينسّق تسجيل أجهزة الفروع وتفعيلها وإيقافها؛ يعيد رمز التفعيل واعتماد الجهاز مرة واحدة ويحفظ بصمتيهما فقط.
/// </summary>
public sealed class RegisteredDeviceService(
    IRegisteredDeviceRepository devices,
    IBranchRepository branches,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    RequestValidator validator)
{
    /// <summary>Long enough to walk to the device, and short because a person can read the code.</summary>
    private static readonly TimeSpan ActivationCodeLifetime = TimeSpan.FromMinutes(30);

    public async Task<Result<DeviceActivationCodeResponse>> RegisterAsync(
        RegisterDeviceRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<DeviceActivationCodeResponse>.Failure(validation.Errors);
        if (!await branches.IsActiveByIdAsync(request.BranchId, cancellationToken))
            return Result<DeviceActivationCodeResponse>.Failure(RegisteredDeviceErrors.BranchNotAvailable);
        if (await devices.ExistsByCodeAsync(request.DeviceCode, cancellationToken))
            return Result<DeviceActivationCodeResponse>.Failure(RegisteredDeviceErrors.CodeInUse(request.DeviceCode));

        var registered = ApplicationResults.RunDomainAction(RegisteredDeviceErrors.RuleViolation, () => RegisteredDevice.Register(
            request.BranchId, request.DeviceCode, request.DisplayName, request.DeviceType));
        if (!registered.IsSuccess)
            return Result<DeviceActivationCodeResponse>.Failure(registered.Errors);

        devices.Add(registered.Data);
        return await IssueActivationCodeAndSaveAsync(registered.Data, cancellationToken);
    }

    public async Task<Result<DeviceActivationCodeResponse>> IssueActivationCodeAsync(
        Guid deviceId, CancellationToken cancellationToken = default)
        => await devices.GetByIdAsync(deviceId, cancellationToken) is { } device
            ? await IssueActivationCodeAndSaveAsync(device, cancellationToken)
            : Result<DeviceActivationCodeResponse>.Failure(RegisteredDeviceErrors.NotFound(deviceId));

    /// <summary>Called by the branch with the code that was entered on the device.</summary>
    public async Task<Result<DeviceActivationResponse>> ActivateAsync(
        DeviceActivationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<DeviceActivationResponse>.Failure(validation.Errors);

        var codeHash = SecretToken.Hash(SecretToken.NormalizeCode(request.ActivationCode));
        if (await devices.FindByActivationCodeAsync(actor.RequireBranchId(), codeHash, cancellationToken) is not { } device)
            return Result<DeviceActivationResponse>.Failure(RegisteredDeviceErrors.InvalidActivationCode);

        var credential = SecretToken.NewKey();
        var activated = ApplicationResults.RunDomainAction(RegisteredDeviceErrors.RuleViolation,
            () => device.Activate(codeHash, SecretToken.Hash(credential), clock.UtcNow.UtcDateTime));
        if (!activated.IsSuccess)
            return Result<DeviceActivationResponse>.Failure(activated.Errors);

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess
            ? Result<DeviceActivationResponse>.Success(new DeviceActivationResponse(device.Id, device.DeviceCode, credential))
            : Result<DeviceActivationResponse>.Failure(commit.Errors);
    }

    public Task<Result> SuspendAsync(Guid deviceId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(deviceId, device => device.Suspend(), cancellationToken);

    public Task<Result> ReactivateAsync(Guid deviceId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(deviceId, device => device.Reactivate(), cancellationToken);

    public Task<Result> RevokeAsync(Guid deviceId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(deviceId, device => device.Revoke(actor.RequireUserId(), clock.UtcNow.UtcDateTime), cancellationToken);

    private async Task<Result<DeviceActivationCodeResponse>> IssueActivationCodeAndSaveAsync(
        RegisteredDevice device, CancellationToken cancellationToken)
    {
        var code = SecretToken.NewCode();
        var expiresAt = clock.UtcNow.UtcDateTime + ActivationCodeLifetime;
        var issued = ApplicationResults.RunDomainAction(RegisteredDeviceErrors.RuleViolation,
            () => device.IssueActivationCode(SecretToken.Hash(code), expiresAt));
        if (!issued.IsSuccess)
            return Result<DeviceActivationCodeResponse>.Failure(issued.Errors);

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess
            ? Result<DeviceActivationCodeResponse>.Success(new DeviceActivationCodeResponse(device.Id, code, expiresAt))
            : Result<DeviceActivationCodeResponse>.Failure(commit.Errors);
    }

    private async Task<Result> LoadChangeAndSaveAsync(Guid deviceId, Action<RegisteredDevice> change, CancellationToken cancellationToken)
    {
        if (await devices.GetByIdAsync(deviceId, cancellationToken) is not { } device)
            return Result.Failure(RegisteredDeviceErrors.NotFound(deviceId));

        var changed = ApplicationResults.RunDomainAction(RegisteredDeviceErrors.RuleViolation, () => change(device));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }
}
