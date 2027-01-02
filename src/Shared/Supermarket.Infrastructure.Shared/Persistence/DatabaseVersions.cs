using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يحدّث قاعدة البيانات بأمر صريح فقط، ويمنع تشغيل البرنامج على قاعدة أقدم منه أو أحدث (TD-67).
/// </summary>
public static class DatabaseVersions
{
    /// <summary>The command line argument that updates the database and ends the program.</summary>
    public const string UpdateCommand = "update-database";

    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);

    /// <summary>Creates the database or brings it to the version of this program. Repeating it changes nothing.</summary>
    public static async Task UpdateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<DbContext>().Database;
        var missing = (await database.GetPendingMigrationsAsync(cancellationToken)).ToArray();
        await database.MigrateAsync(cancellationToken);
        Console.WriteLine(missing.Length == 0 ? "The database is already up to date." : $"Applied: {string.Join(", ", missing)}.");
    }

    /// <summary>
    /// Ends the start with a clear message when the database has another version than the program. A server that is still
    /// starting is not an error, for example after the computer was switched on, so this waits for it.
    /// </summary>
    public static async Task EnsureDatabaseVersionAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseVersions));
        while (true)
        {
            await using var scope = services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<DbContext>().Database;
            try
            {
                var applied = (await database.GetAppliedMigrationsAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);
                var known = database.GetMigrations().ToHashSet(StringComparer.Ordinal);
                if (!known.IsSubsetOf(applied))
                    throw new InvalidOperationException(
                        $"The database is older than this program. Back it up, then run this program once with '{UpdateCommand}'.");
                if (!applied.IsSubsetOf(known))
                    throw new InvalidOperationException("The database is newer than this program. Install the version that last updated it.");
                return;
            }
            catch (DbException exception)
            {
                logger.LogWarning("The database cannot be reached yet: {Reason} Trying again.", exception.Message);
            }
            await Task.Delay(RetryInterval, cancellationToken);
        }
    }
}
