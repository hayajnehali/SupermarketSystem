using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يتيح مقارنة RowVersion كرقم داخل الاستعلامات؛ SQL Server يزيد هذا الرقم مع كل تعديل في قاعدة البيانات كلها.
/// </summary>
public static class RowVersions
{
    /// <summary>The row version as a number, so that a query can compare and order it.</summary>
    public static long ToNumber(byte[] rowVersion) => throw OnlyInQueries();

    /// <summary>The lowest row version that an open transaction still holds, or the next one to be given.</summary>
    public static byte[] LowestUncommitted() => throw OnlyInQueries();

    public static void Register(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDbFunction(((Func<byte[]>)LowestUncommitted).Method).HasName("MIN_ACTIVE_ROWVERSION").IsBuiltIn();
        modelBuilder.HasDbFunction(((Func<byte[], long>)ToNumber).Method).HasTranslation(arguments =>
            new SqlUnaryExpression(ExpressionType.Convert, arguments[0], typeof(long), new LongTypeMapping("bigint")));
    }

    private static InvalidOperationException OnlyInQueries() => new("This function runs only inside a database query.");
}
