using Central.Domain.Organization.RegisteredDevices;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Organization.RegisteredDevices.Filters;

/// <summary>Search criteria for devices; the text matches the device code or name.</summary>
public sealed class RegisteredDeviceFilter : BaseFilter
{
    public string? Search { get; init; }
    public Guid? BranchId { get; init; }
    public RegisteredDeviceStatus? Status { get; init; }
}
