using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Errors;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يتعرّف على تعارضات الحفظ المتوقعة في SQL Server؛ أي خطأ آخر يبقى كما هو.
/// </summary>
public static class SaveConflicts
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;
    private const int ConstraintViolation = 547;
    private const int DeadlockVictim = 1205;

    /// <summary>The expected conflict behind a failed save, or null.</summary>
    public static PersistenceConflictException? FindConflict(DbUpdateException exception) => exception switch
    {
        DbUpdateConcurrencyException => new(PersistenceConflictException.ConcurrentChange,
            "The record was changed by another operation. Reload it and try again.", exception),
        // SQL Server undid this save so that another one could finish; it is the same situation as a changed record.
        { InnerException: SqlException { Number: DeadlockVictim } } => new(PersistenceConflictException.ConcurrentChange,
            "Another operation used the same records. Try again.", exception),
        { InnerException: SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation } } => new(
            PersistenceConflictException.DuplicateValue, "A record with the same unique value already exists.", exception),
        { InnerException: SqlException { Number: ConstraintViolation } } => new(PersistenceConflictException.InvalidReference,
            "The change refers to a record that does not exist or is in use.", exception),
        _ => null
    };
}
