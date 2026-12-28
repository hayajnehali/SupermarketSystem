using Central.Application.Organization.RegisteredDevices.DTOs;
using Central.Application.Organization.RegisteredDevices.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.RegisteredDevices.ReadServices;

/// <summary>Read-only device queries that project straight to response models.</summary>
public interface IRegisteredDeviceReadService
{
    Task<Result<PagedResult<RegisteredDeviceResponse>>> SearchAsync(RegisteredDeviceFilter filter, CancellationToken cancellationToken);
    Task<Result<RegisteredDeviceResponse>> GetAsync(Guid deviceId, CancellationToken cancellationToken);
}
