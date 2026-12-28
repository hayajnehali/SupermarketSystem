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
}
