using Central.Application.Abstractions;
using Central.Application.Sales.BranchSalesInvoices.Errors;
using Central.Application.Sales.BranchSalesInvoices.Repositories;
using Central.Application.Sales.BranchSalesInvoices.Requests;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Sales.BranchSalesInvoices.Services;

/// <summary>
/// يسجل أن موظفاً نظر في مشاكل فاتورة وما وجده؛ الفاتورة نفسها لا تتغير.
/// </summary>
public sealed class InvoiceIssueService(
    IBranchSalesInvoiceRepository invoices, ICentralUnitOfWork unitOfWork, IClock clock, ICurrentActor actor, RequestValidator validator)
{
    public async Task<Result> ResolveIssuesAsync(
        Guid salesInvoiceId, InvoiceIssueResolutionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (await invoices.FindByInvoiceIdAsync(salesInvoiceId, cancellationToken) is not { } invoice)
            return Result.Failure(BranchSalesInvoiceErrors.NotFound(salesInvoiceId));

        var resolved = ApplicationResults.RunDomainAction(BranchSalesInvoiceErrors.RuleViolation,
            () => invoice.ResolveIssues(actor.RequireEmployeeId(), request.Note, clock.UtcNow.UtcDateTime));
        return resolved.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : resolved;
    }
}
