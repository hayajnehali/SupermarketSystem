using Central.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Central.Infrastructure.Identity;

/// <summary>
/// مخزن حسابات Identity الذي يجهّز التغييرات فقط، ويحفظها Unit of Work مع بقية العملية.
/// </summary>
public sealed class UserStore : UserOnlyStore<User, CentralDbContext, Guid>
{
    public UserStore(CentralDbContext context) : base(context) => AutoSaveChanges = false;

    /// <summary>
    /// The base method attaches the account again, which forgets the stored concurrency stamp. That is harmless when
    /// every update saves at once, but here a second update in one use case would always end in a false conflict.
    /// </summary>
    public override Task<IdentityResult> UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        cancellationToken.ThrowIfCancellationRequested();
        if (Context.Entry(user).State == EntityState.Detached)
            return base.UpdateAsync(user, cancellationToken);

        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        return Task.FromResult(IdentityResult.Success);
    }
}
