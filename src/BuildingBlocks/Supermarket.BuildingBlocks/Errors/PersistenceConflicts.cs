using Supermarket.BuildingBlocks.Results;

namespace Supermarket.BuildingBlocks.Errors;

/// <summary>
/// يحوّل تعارض الحفظ إلى Result بالطريقة نفسها في المركز والفرع.
/// </summary>
public static class PersistenceConflicts
{
    /// <summary>Runs the one save of a use case and reports a rejected save as a conflict.</summary>
    public static async Task<Result> ToResultAsync(Func<Task<int>> save)
    {
        ArgumentNullException.ThrowIfNull(save);
        try
        {
            await save();
            return Result.Success();
        }
        catch (PersistenceConflictException exception)
        {
            return Result.Failure(Error.Conflict(exception.Code, exception.Message));
        }
    }
}
