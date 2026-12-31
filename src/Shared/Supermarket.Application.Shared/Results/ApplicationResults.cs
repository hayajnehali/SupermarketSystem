using Supermarket.Application.Shared.Abstractions;
using Supermarket.BuildingBlocks.Errors;
using Supermarket.BuildingBlocks.Results;

namespace Supermarket.Application.Shared.Results;

/// <summary>
/// يحوّل حالات الفشل المتوقعة عند حدود Application إلى Result: رفض Domain وتعارض الحفظ.
/// </summary>
public static class ApplicationResults
{
    /// <summary>
    /// Runs one Domain call. Domain rejects bad values with ArgumentException and broken rules with
    /// InvalidOperationException. The rule code applies when the exception carries no code of its own.
    /// Pass Domain calls only, so that defects in other code are not hidden.
    /// </summary>
    public static Result<T> RunDomainAction<T>(string ruleCode, Func<T> domainCall)
    {
        try
        {
            return Result<T>.Success(domainCall());
        }
        catch (ArgumentException exception)
        {
            return Result<T>.Failure(DomainRejections.ToError(exception));
        }
        catch (InvalidOperationException exception)
        {
            return Result<T>.Failure(DomainRejections.ToError(exception, ruleCode));
        }
    }

    public static Result RunDomainAction(string ruleCode, Action domainCall)
        => RunDomainAction(ruleCode, () =>
        {
            domainCall();
            return true;
        });

    /// <summary>Commits the use case once and reports a rejected save as a conflict.</summary>
    public static Task<Result> CommitAsync(this IUnitOfWork unitOfWork, CancellationToken cancellationToken)
        => PersistenceConflicts.ToResultAsync(() => unitOfWork.SaveChangesAsync(cancellationToken));
}
