using Central.Domain.Organization.RegisteredDevices;

namespace Central.Application.Organization.RegisteredDevices.Repositories;

/// <summary>Persistence contract for the RegisteredDevice aggregate root.</summary>
public interface IRegisteredDeviceRepository
{
    Task<RegisteredDevice?> GetByIdAsync(Guid deviceId, CancellationToken cancellationToken);

    /// <summary>The device of this branch that waits for the activation code.</summary>
    Task<RegisteredDevice?> FindByActivationCodeAsync(Guid branchId, string codeHash, CancellationToken cancellationToken);
    Task<bool> ExistsByCodeAsync(string deviceCode, CancellationToken cancellationToken);
    void Add(RegisteredDevice device);
}
