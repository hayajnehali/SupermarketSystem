using Central.Application.Abstractions;
using Supermarket.BuildingBlocks.Errors;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Results;

/// <summary>
/// يحوّل حالات الفشل المتوقعة عند حدود Application إلى Result: رفض Domain وتعارض الحفظ.
/// </summary>
internal static class ApplicationResults
{
    /// <summary>
    /// Runs one Domain call. Domain rejects bad values with ArgumentException and broken rules with
    /// InvalidOperationException. The rule code applies when the exception carries no code of its own.
    /// Pass Domain calls only, so that defects in other code are not hidden.
    /// </summary>
    public static Result<T> FromDomain<T>(string ruleCode, Func<T> domainCall)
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

    public static Result FromDomain(string ruleCode, Action domainCall)
        => FromDomain(ruleCode, () =>
        {
            domainCall();
            return true;
        });

    /// <summary>Commits the use case once and reports a rejected save as a conflict.</summary>
    public static async Task<Result> CommitAsync(this ICentralUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (PersistenceConflictException exception)
        {
            return Result.Failure(Error.Conflict(exception.Code, exception.Message));
        }
    }
}
