using Central.Application.Organization.RegisteredDevices.DTOs;
using Central.Application.Organization.RegisteredDevices.Errors;
using Central.Application.Organization.RegisteredDevices.Filters;
using Central.Application.Organization.RegisteredDevices.ReadServices;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.RegisteredDevices;
using Central.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.RegisteredDevices.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة أجهزة الفروع بإسقاط مباشر ودون تتبّع، ولا يعيد أي بصمة.
/// </summary>
public sealed class RegisteredDeviceReadService(
    IBaseRepository<RegisteredDevice> devices, IBaseRepository<Branch> branches) : IRegisteredDeviceReadService
{
    public async Task<Result<PagedResult<RegisteredDeviceResponse>>> SearchAsync(
        RegisteredDeviceFilter filter, CancellationToken cancellationToken)
    {
        var query = devices.Query().AsNoTracking();
        if (filter.BranchId is { } branchId)
            query = query.Where(x => x.BranchId == branchId);
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.DeviceCode.Contains(term) || x.DisplayName.Contains(term));

        var page = await ToResponse(query.OrderBy(x => x.DeviceCode)).ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<RegisteredDeviceResponse>>.Success(page);
    }

    public async Task<Result<RegisteredDeviceResponse>> GetAsync(Guid deviceId, CancellationToken cancellationToken)
        => await ToResponse(devices.Query().AsNoTracking().Where(x => x.Id == deviceId))
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<RegisteredDeviceResponse>.Success(found)
            : Result<RegisteredDeviceResponse>.Failure(RegisteredDeviceErrors.NotFound(deviceId));

    private IQueryable<RegisteredDeviceResponse> ToResponse(IQueryable<RegisteredDevice> query)
        => query.Join(branches.Query(), x => x.BranchId, b => b.Id, (x, b) => new RegisteredDeviceResponse(
            x.Id, b.Id, b.BranchCode, b.Name, x.DeviceCode, x.DisplayName, x.DeviceType, x.Status,
            x.ActivationCodeExpiresAtUtc, x.ActivatedAtUtc, x.RevokedAtUtc, x.RevokedByUserId));
}
