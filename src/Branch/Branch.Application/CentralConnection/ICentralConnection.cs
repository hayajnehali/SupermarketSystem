using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Branch.Application.CentralConnection;

/// <summary>
/// The requests that the branch sends to Central. The branch key identifies the branch in all of them.
/// An expected failure is a result, so that the branch keeps working without Central.
/// </summary>
public interface ICentralConnection
{
    Task<Result<BranchAccessSnapshotResponse>> GetAccessSnapshotAsync(
        BranchAccessSnapshotRequest request, CancellationToken cancellationToken);

    Task<Result<DeviceActivationResponse>> ActivateDeviceAsync(
        DeviceActivationRequest request, CancellationToken cancellationToken);
}
