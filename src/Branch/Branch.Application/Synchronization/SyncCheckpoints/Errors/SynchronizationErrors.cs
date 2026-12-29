using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Synchronization.SyncCheckpoints.Errors;

/// <summary>
/// أخطاء المزامنة المتوقعة؛ تظهر في سجل الـWorker فقط.
/// </summary>
public static class SynchronizationErrors
{
    public static readonly Error AccessNotReceived = Error.Conflict(
        "Synchronization.AccessNotReceived", "This server has not received the access of its branch yet, so it does not know its branch.");
}
