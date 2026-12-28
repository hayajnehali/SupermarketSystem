using Branch.Application.Organization.AccessSnapshots.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Branch.Worker.Synchronization;

/// <summary>
/// يسأل المركز كل دقيقة عن موظفي الفرع وصلاحياتهم وأجهزته؛ يستمر بعد أي فشل، وتبقى آخر نسخة صالحة حتى تنتهي مدتها.
/// </summary>
internal sealed class AccessSnapshotWorker(IServiceScopeFactory scopes, ILogger<AccessSnapshotWorker> logger) : BackgroundService
{
    /// <summary>The recorded actor of these writes, because no employee is signed in.</summary>
    public static readonly Guid ActorId = new("de910000-0000-4000-8000-000000000002");

    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            await SynchronizeAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SynchronizeAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<AccessSnapshotService>().SynchronizeAsync(cancellationToken);
            if (!result.IsSuccess)
                logger.LogWarning("The access snapshot was not updated: {Reason}", result.Errors[0].Description);
            else if (result.Data == AccessSnapshotOutcome.Activated)
                logger.LogInformation("A new access snapshot is active.");
        }
        catch (Exception exception) when (exception is not (OperationCanceledException or OptionsValidationException))
        {
            // One bad answer or a database that is restarting must not end the synchronization for good.
            logger.LogError(exception, "The access snapshot could not be processed. The previous one stays active.");
        }
    }
}
