using Branch.Application.Organization.OfflineCredentials.Repositories;
using Branch.Domain.Organization.OfflineCredentials;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Organization.OfflineCredentials.Repositories;

/// <summary>
/// يحمّل بيانات الدخول دون إنترنت ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class OfflineCredentialRepository(IBaseRepository<OfflineCredential> repository) : IOfflineCredentialRepository
{
    public Task<OfflineCredential?> GetByEmployeeAsync(Guid employeeId, CancellationToken cancellationToken)
        => repository.Query().FirstOrDefaultAsync(x => x.EmployeeId == employeeId, cancellationToken);

    public Task<OfflineCredential?> GetLatestByUserNameAsync(string normalizedUserName, CancellationToken cancellationToken)
        => repository.Query().Where(x => x.UserName == normalizedUserName)
            .OrderByDescending(x => x.VerifiedAtUtc).ThenBy(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(OfflineCredential credential) => repository.Add(credential);
}
