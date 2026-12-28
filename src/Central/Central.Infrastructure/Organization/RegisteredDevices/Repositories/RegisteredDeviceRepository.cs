using Central.Application.Organization.RegisteredDevices.Repositories;
using Central.Domain.Organization.RegisteredDevices;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.RegisteredDevices.Repositories;

/// <summary>
/// يحمّل الجهاز بمعرّفه أو برمز تفعيله ضمن فرعه، ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class RegisteredDeviceRepository(IBaseRepository<RegisteredDevice> repository) : IRegisteredDeviceRepository
{
    public Task<RegisteredDevice?> GetByIdAsync(Guid deviceId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(deviceId, cancellationToken);

    public Task<RegisteredDevice?> FindByActivationCodeAsync(Guid branchId, string codeHash, CancellationToken cancellationToken)
        => repository.Query().FirstOrDefaultAsync(
            x => x.BranchId == branchId && x.ActivationCodeHash == codeHash, cancellationToken);

    public Task<bool> ExistsByCodeAsync(string deviceCode, CancellationToken cancellationToken)
        => repository.ExistsAsync(x => x.DeviceCode == deviceCode, cancellationToken);

    public void Add(RegisteredDevice device) => repository.Add(device);
}
