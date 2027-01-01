namespace Supermarket.BuildingBlocks.Identity;

/// <summary>
/// يفرض وجود مستخدم موثّق لكل عملية حفظ مدققة.
/// </summary>
public static class CurrentActorExtensions
{
    public static Guid RequireUserId(this ICurrentActor actor)
        => actor is { IsAuthenticated: true, UserId: { } userId } && userId != Guid.Empty
            ? userId
            : throw new InvalidOperationException(
                "An authenticated actor with a valid UserId is required for audited writes. " +
                "System-initiated writes must use an explicitly configured service actor.");

    /// <summary>The branch of a request that a branch key authenticated; it never comes from the request itself.</summary>
    public static Guid RequireBranchId(this ICurrentActor actor)
        => actor is { IsAuthenticated: true, BranchId: { } branchId } && branchId != Guid.Empty
            ? branchId
            : throw new InvalidOperationException("The operation needs an authenticated branch.");

    /// <summary>The signed-in employee who carries out an operation.</summary>
    public static Guid RequireEmployeeId(this ICurrentActor actor)
        => actor is { IsAuthenticated: true, EmployeeId: { } employeeId } && employeeId != Guid.Empty
            ? employeeId
            : throw new InvalidOperationException("The operation needs a signed-in employee.");

    /// <summary>The device from which the employee works.</summary>
    public static Guid RequireDeviceId(this ICurrentActor actor)
        => actor is { IsAuthenticated: true, DeviceId: { } text } && Guid.TryParse(text, out var deviceId) && deviceId != Guid.Empty
            ? deviceId
            : throw new InvalidOperationException("The operation needs a known device.");
}
